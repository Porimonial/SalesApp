using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using SalesApp.Data;

namespace SalesApp.Api.Services
{
    /// <summary>
    /// Списание товара без продаж: уменьшает остаток партии, но не создаёт запись Sales
    /// и не увеличивает выручку.
    /// </summary>
    public class WriteOffService
    {
        private readonly IDbProvider _db;
        private readonly StockService _stock;

        public WriteOffService(IDbProvider db, StockService stock)
        {
            _db = db;
            _stock = stock;
        }

        public Task<WriteOffResult> CreateAsync(WriteOffRequest request)
        {
            if (request == null) throw new ApiException(400, "Пустой запрос списания");
            var date = SalesService.ParseDate(request.Date, "дата списания");
            var dateText = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (request.ProductTypeId <= 0) throw new ApiException(400, "Выберите изделие");
            if (request.Quantity <= 0) throw new ApiException(400, "Количество должно быть больше нуля");

            return _db.InTransactionAsync(async session =>
            {
                var productRows = await session.QueryAsync(
                    SqlResources.Get("Catalog/ProductInfo"), request.ProductTypeId);
                if (productRows.Count == 0) throw new ApiException(400, "Вид изделия не найден");
                var productName = productRows[0]["Name"]?.ToString() ?? string.Empty;
                var unit = productRows[0]["Unit"]?.ToString() ?? "штуки";

                var batchRows = await session.QueryAsync(
                    SqlResources.Get("Stock/BatchAvailability"), request.ProductTypeId, dateText, dateText);
                var batches = batchRows.Select(StockService.MapBatch).Where(b => b.Remaining > 0).ToList();
                var reserved = await _stock.ReservedAsync(request.ProductTypeId);
                var total = batches.Sum(b => b.Remaining) - reserved;
                if (total < request.Quantity)
                {
                    throw new ApiException(400,
                        $"Недостаточно свободных остатков изделия «{productName}» на {dateText}: свободно {total}, запрошено {request.Quantity}");
                }

                var result = new WriteOffResult
                {
                    Date = dateText,
                    Quantity = request.Quantity
                };
                var need = request.Quantity;
                foreach (var batch in batches)
                {
                    if (need <= 0) break;
                    var take = Math.Min(need, batch.Remaining);
                    var id = await session.InsertAsync(SqlResources.Get("WriteOffs/Insert"),
                        dateText, request.ProductTypeId, batch.Id, take, unit, request.Comment ?? string.Empty);
                    result.Lines.Add(new WriteOffLineDto
                    {
                        Id = id,
                        Date = dateText,
                        ProductTypeId = request.ProductTypeId,
                        ProductName = productName,
                        BatchId = batch.Id,
                        ProductionDate = batch.ProductionDate,
                        Quantity = take,
                        Unit = unit,
                        Comment = request.Comment ?? string.Empty
                    });
                    result.Id = id;
                    need -= take;
                }
                return result;
            });
        }

        public async Task<List<WriteOffLineDto>> ListAsync()
        {
            var rows = await _db.QueryAsync(SqlResources.Get("WriteOffs/List"));
            return rows.Select(row => new WriteOffLineDto
            {
                Id = Convert.ToInt64(row["Id"], CultureInfo.InvariantCulture),
                Date = row["Date"]?.ToString() ?? string.Empty,
                ProductTypeId = Convert.ToInt32(row["ProductTypeId"], CultureInfo.InvariantCulture),
                ProductName = row["ProductName"]?.ToString() ?? string.Empty,
                BatchId = Convert.ToInt32(row["BatchId"] ?? 0, CultureInfo.InvariantCulture),
                ProductionDate = row["ProductionDate"]?.ToString() ?? string.Empty,
                Quantity = Convert.ToInt32(row["Quantity"], CultureInfo.InvariantCulture),
                Unit = row["Unit"]?.ToString() ?? string.Empty,
                Comment = row["Comment"]?.ToString() ?? string.Empty
            }).ToList();
        }

        public Task<int> DeleteAsync(long id)
        {
            return _db.ExecuteAsync(SqlResources.Get("WriteOffs/Delete"), id);
        }
    }
}
