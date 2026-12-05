using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using SalesApp.Api.Services;
using Tesseract;

namespace SalesApp.Api.Services
{
    public class ExpenseRecognitionService
    {
        private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp", ".tif", ".tiff" };
        private const long MaxPhotoBytes = 8L * 1024 * 1024;
        private static readonly Regex MoneyRegex = new Regex(@"(?<!\d)(\d{1,3}(?:[ \u00A0]\d{3})+|\d+)(?:[.,](\d{2}))?(?!\d)", RegexOptions.Compiled);
        private static readonly Regex QtyRegex = new Regex(@"(?<qty>\d+(?:[.,]\d+)?)\s*(?<unit>шт|штуки|уп|упаковк\w*|кг|г|л|мл)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex SkipRegex = new Regex(@"итог|всего|сдача|наличн|безнал|карта|скидк|ндс|касс|чек|терминал|смена|адрес|тел|инн|сайт|спасибо", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly IWebHostEnvironment _environment;

        public ExpenseRecognitionService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public ExpenseRecognitionResult Recognize(IFormFile file)
        {
            if (file == null || file.Length == 0) throw new ApiException(400, "Загрузите фото чека");
            if (file.Length > MaxPhotoBytes) throw new ApiException(400, "Фото слишком большое (максимум 8 МБ)");

            var fileName = Path.GetFileName(file.FileName ?? "receipt");
            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            if (!AllowedImageExtensions.Contains(ext)) ext = ".jpg";

            var webRoot = _environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploads = Path.Combine(webRoot, "uploads");
            Directory.CreateDirectory(uploads);
            var stored = Guid.NewGuid().ToString("N") + ext;
            var fullPath = Path.Combine(uploads, stored);
            using (var stream = File.Create(fullPath))
            {
                file.CopyTo(stream);
            }

            var tessData = ResolveTessDataPath();
            string rawText;
            try
            {
                using (var engine = new TesseractEngine(tessData, "rus+eng", EngineMode.Default))
                using (var img = Pix.LoadFromFile(fullPath))
                using (var page = engine.Process(img))
                {
                    rawText = page.GetText() ?? string.Empty;
                }
            }
            catch (Exception ex)
            {
                throw new ApiException(500, "Не удалось распознать чек: " + ex.Message);
            }

            var lines = ParseLines(rawText);
            return new ExpenseRecognitionResult
            {
                PhotoPath = "/uploads/" + stored,
                RawText = rawText.Trim(),
                Lines = lines
            };
        }

        private string ResolveTessDataPath()
        {
            var contentRoot = _environment.ContentRootPath ?? Directory.GetCurrentDirectory();
            var candidates = new[]
            {
                Path.Combine(contentRoot, "tessdata"),
                Path.Combine(AppContext.BaseDirectory, "tessdata"),
                Path.Combine(contentRoot, "bin", "Debug", "net5.0", "tessdata")
            };
            foreach (var c in candidates)
            {
                if (File.Exists(Path.Combine(c, "rus.traineddata"))) return c;
            }
            throw new ApiException(500, "Не найдены файлы OCR (tessdata/rus.traineddata). Добавьте tessdata в папку приложения.");
        }

        private static List<ExpenseRecognitionLine> ParseLines(string rawText)
        {
            var result = new List<ExpenseRecognitionLine>();
            if (string.IsNullOrWhiteSpace(rawText)) return result;

            var rawLines = rawText
                .Replace('\r', '\n')
                .Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(l => Regex.Replace(l.Trim(), @"\s{2,}", " "))
                .Where(l => l.Length > 2)
                .ToList();

            foreach (var line in rawLines)
            {
                if (SkipRegex.IsMatch(line)) continue;
                var moneyMatches = MoneyRegex.Matches(line);
                if (moneyMatches.Count == 0) continue;

                var amountToken = moneyMatches[moneyMatches.Count - 1];
                var amount = ParseMoney(amountToken);
                if (amount <= 0) continue;

                var name = line.Substring(0, amountToken.Index).Trim();
                var qtyMatch = QtyRegex.Match(name);
                var quantity = 1.0;
                var unit = "шт.";
                if (qtyMatch.Success)
                {
                    var q = ParseDouble(qtyMatch.Groups["qty"].Value);
                    if (q > 0) quantity = q;
                    unit = NormalizeUnit(qtyMatch.Groups["unit"].Value);
                    name = (name.Substring(0, qtyMatch.Index) + " " + name.Substring(qtyMatch.Index + qtyMatch.Length)).Trim();
                }
                else if (moneyMatches.Count >= 2)
                {
                    var maybeQty = ParseMoney(moneyMatches[moneyMatches.Count - 2]);
                    if (maybeQty > 0 && maybeQty < 1000)
                    {
                        var priceLike = amount / maybeQty;
                        if (priceLike > 0 && priceLike < 100000) quantity = maybeQty;
                    }
                }

                name = MoneyRegex.Replace(name, " ");
                name = Regex.Replace(name, @"\b(x|х|×|=)\b", " ", RegexOptions.IgnoreCase);
                name = Regex.Replace(name, @"[^\p{L}\p{Nd}\s\.\-/%]", " ");
                name = Regex.Replace(name, @"\s{2,}", " ").Trim(' ', ':', '-', '*', '.', '/', '%');
                if (name.Length < 2) continue;
                if (Regex.IsMatch(name, @"^\d+$")) continue;
                if (name.Length > 80) name = name.Substring(0, 80).Trim();

                result.Add(new ExpenseRecognitionLine
                {
                    Name = name,
                    Quantity = quantity,
                    Unit = unit,
                    Amount = Math.Round(amount, 2),
                    RawText = line
                });
            }

            // Merge obvious split lines: amount-only line attached to previous name
            var merged = new List<ExpenseRecognitionLine>();
            foreach (var item in result)
            {
                if (merged.Count > 0 && item.Name.Length < 3)
                {
                    merged[merged.Count - 1].Amount += item.Amount;
                }
                else merged.Add(item);
            }

            return merged
                .GroupBy(x => x.Name.ToLowerInvariant() + "|" + x.Amount.ToString(CultureInfo.InvariantCulture))
                .Select(g => g.First())
                .ToList();
        }

        private static double ParseMoney(Match m)
        {
            var whole = m.Groups[1].Value.Replace(" ", "").Replace("\u00A0", "");
            var frac = m.Groups[2].Success ? m.Groups[2].Value : "00";
            if (!double.TryParse(whole + "." + frac, NumberStyles.Any, CultureInfo.InvariantCulture, out var value)) return 0;
            return value;
        }

        private static double ParseDouble(string s)
        {
            s = (s ?? "").Replace(',', '.').Trim();
            return double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : 0;
        }

        private static string NormalizeUnit(string unit)
        {
            unit = (unit ?? "").Trim().ToLowerInvariant();
            if (unit.StartsWith("уп")) return "уп.";
            if (unit.StartsWith("кг")) return "кг";
            if (unit == "г") return "г";
            if (unit == "л") return "л";
            if (unit == "мл") return "мл";
            return "шт.";
        }
    }
}
