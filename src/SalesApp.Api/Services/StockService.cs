using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using SalesApp.Data;

namespace SalesApp.Api.Services
{
    /// <summary>
    /// Общий расчёт доступных остатков по партиям. Используется продажами, заказами
    /// и списанием, чтобы все формы видели одинаковое количество товара.
    /// </summary>
    public class StockService
    {
        private readonly IDbProvider _db;

        public StockService(IDbProvider db)
        {
            _db = db;
        }

        public sealed class Batch
        {
            public int Id { get; set; }
            public string ProductionDate { get; set; }
            public int Remaining { get; set; }
        }

        public static Batch MapBatch(Dictionary<string, object> row)
        {
            return new Batch
            {
                Id = Convert.ToInt32(row["Id"], CultureInfo.InvariantCulture),
                ProductionDate = row["ProductionDate"]?.ToString() ?? string.Empty,
                Remaining = Convert.ToInt32(row["Produced"], CultureInfo.InvariantCulture)
                          - Convert.ToInt32(row["Sold"], CultureInfo.InvariantCulture)
                          - Convert.ToInt32(row["WrittenOff"], CultureInfo.InvariantCulture)
            };
        }

        public async Task<List<Batch>> AvailableBatchesAsync(int productTypeId, string dateText)
        {
            var rows = await _db.QueryAsync(SqlResources.Get("Stock/BatchAvailability"), productTypeId, dateText, dateText);
            return rows.Select(MapBatch).Where(row => row.Remaining > 0).ToList();
        }

        /// <summary>
        /// Свободный остаток на дату с учётом брони других активных заказов.
        /// </summary>
        public async Task<int> AvailableAsync(int productTypeId, string dateText, long? excludeOrderId = null)
        {
            var batches = await AvailableBatchesAsync(productTypeId, dateText);
            var reserved = await ReservedAsync(productTypeId, excludeOrderId);
            return Math.Max(0, batches.Sum(b => b.Remaining) - reserved);
        }

        /// <summary>
        /// Количество, зарезервированное активными (не завершёнными) заказами.
        /// </summary>
        public Task<int> ReservedAsync(int productTypeId, long? excludeOrderId = null)
        {
            return ReservedAsync(_db, productTypeId, excludeOrderId);
        }

        /// <summary>
        /// Та же бронь, но в рамках уже открытой транзакции (например, при выполнении заказа).
        /// </summary>
        public async Task<int> ReservedAsync(IDbSession session, int productTypeId, long? excludeOrderId = null)
        {
            var value = await session.ScalarAsync(SqlResources.Get("Stock/Reserved"),
                productTypeId, excludeOrderId.HasValue ? (object)excludeOrderId.Value : null);
            return Convert.ToInt32(value ?? 0, CultureInfo.InvariantCulture);
        }
    }
}
