using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using SalesApp.Api.Services;

namespace SalesApp.Api.Controllers
{
    /// <summary>
    /// Универсальная точка ввода. Формы присылают JSON: tableName, operation и values.
    /// Сервис сам строит INSERT / UPDATE / DELETE для указанной таблицы.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class DataController : ControllerBase
    {
        private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        private const long MaxPhotoBytes = 8L * 1024 * 1024;

        private readonly MutationService _mutation;
        private readonly IWebHostEnvironment _environment;

        public DataController(MutationService mutation, IWebHostEnvironment environment)
        {
            _mutation = mutation;
            _environment = environment;
        }

        [HttpGet("{tableName}")]
        public async Task<IActionResult> Get(string tableName)
        {
            var rows = await _mutation.GetRowsAsync(tableName);
            return Ok(rows);
        }

        [HttpPost]
        public async Task<IActionResult> Post([FromBody] MutationRequest request)
        {
            await HandlePhotoAsync(request);
            var result = await _mutation.ApplyAsync(request);
            return Ok(result);
        }

        [HttpPut]
        public async Task<IActionResult> Put([FromBody] MutationRequest request)
        {
            if (request != null && string.IsNullOrWhiteSpace(request.Operation)) request.Operation = "update";
            await HandlePhotoAsync(request);
            var result = await _mutation.ApplyAsync(request);
            return Ok(result);
        }

        [HttpDelete]
        public async Task<IActionResult> Delete([FromBody] MutationRequest request)
        {
            if (request != null && string.IsNullOrWhiteSpace(request.Operation)) request.Operation = "delete";
            var result = await _mutation.ApplyAsync(request);
            return Ok(result);
        }

        private async Task HandlePhotoAsync(MutationRequest request)
        {
            if (request?.Values == null ||
                !request.Values.TryGetValue("PhotoBase64", out var photoElement) ||
                photoElement.ValueKind != JsonValueKind.String)
            {
                return;
            }

            var isProduct = string.Equals(request.TableName, "ProductTypes", StringComparison.OrdinalIgnoreCase);
            var isExpense = string.Equals(request.TableName, "IngredientExpenses", StringComparison.OrdinalIgnoreCase);
            if (!isProduct && !isExpense)
            {
                request.Values.Remove("PhotoBase64");
                request.Values.Remove("PhotoFileName");
                return;
            }

            request.Values.Remove("PhotoBase64");
            var base64 = photoElement.GetString() ?? string.Empty;
            var commaIndex = base64.IndexOf(',');
            if (commaIndex >= 0 && base64.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                base64 = base64.Substring(commaIndex + 1);
            }
            if (string.IsNullOrWhiteSpace(base64)) return;

            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(base64);
            }
            catch (FormatException)
            {
                throw new ApiException(400, "Не удалось прочитать загруженное фото");
            }
            if (bytes.Length == 0) return;
            if (bytes.Length > MaxPhotoBytes) throw new ApiException(400, "Фото слишком большое (максимум 8 МБ)");

            var fileName = "product";
            if (request.Values.TryGetValue("PhotoFileName", out var nameElement) &&
                nameElement.ValueKind == JsonValueKind.String)
            {
                fileName = Path.GetFileName(nameElement.GetString() ?? "product");
            }
            request.Values.Remove("PhotoFileName");

            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            if (!AllowedImageExtensions.Contains(extension)) extension = ".png";

            var webRoot = _environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadsDirectory = Path.Combine(webRoot, "uploads");
            Directory.CreateDirectory(uploadsDirectory);
            var storedName = Guid.NewGuid().ToString("N") + extension;
            await System.IO.File.WriteAllBytesAsync(Path.Combine(uploadsDirectory, storedName), bytes);

            using (var document = JsonDocument.Parse(JsonSerializer.Serialize("/uploads/" + storedName)))
            {
                request.Values["PhotoPath"] = document.RootElement.Clone();
            }
        }
    }
}
