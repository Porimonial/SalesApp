using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using SalesApp.Data;

namespace SalesApp.Api.Services
{
    public class ReportsService
    {
        private readonly IDbProvider _db;

        public ReportsService(IDbProvider db)
        {
            _db = db;
        }

        public async Task<DashboardDto> GetDashboardAsync(string dateValue = null, long? excludeOrderId = null)
        {
            var date = ResolveDate(dateValue);
            var dateText = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var rows = await _db.QueryAsync(SqlResources.Get("Reports/BatchStock"), dateText);
            var prices = await LoadPricesAsync(dateText);
            var reservedByProduct = await LoadReservedByProductAsync(excludeOrderId);

            var grouped = new Dictionary<int, StockItemDto>();
            foreach (var row in rows)
            {
                var produced = ToInt(row["Produced"]);
                var sold = ToInt(row["Sold"]);
                var writtenOff = ToInt(row["WrittenOff"]);
                var remaining = produced - sold - writtenOff;
                if (remaining < 0) continue;

                var productId = ToInt(row["ProductTypeId"]);
                if (!grouped.TryGetValue(productId, out var item))
                {
                    var price = prices.TryGetValue(productId, out var p) ? p : (double?)null;
                    item = new StockItemDto
                    {
                        ProductTypeId = productId,
                        ProductName = ToStringOrEmpty(row["ProductName"]),
                        Unit = ToStringOrEmpty(row["Unit"]),
                        PhotoPath = ToStringOrEmpty(row["PhotoPath"]),
                        EarliestProductionDate = ToStringOrEmpty(row["ProductionDate"]),
                        NearestExpirationDate = ToStringOrEmpty(row["ExpirationDate"]),
                        LatestPrice = price
                    };
                    grouped[productId] = item;
                }

                item.Quantity += remaining;
                var productionDate = ToStringOrEmpty(row["ProductionDate"]);
                if (string.CompareOrdinal(productionDate, item.EarliestProductionDate) < 0)
                {
                    item.EarliestProductionDate = productionDate;
                }
                var expirationDate = ToStringOrEmpty(row["ExpirationDate"]);
                if (!string.IsNullOrEmpty(expirationDate) &&
                    (string.IsNullOrEmpty(item.NearestExpirationDate) ||
                     string.CompareOrdinal(expirationDate, item.NearestExpirationDate) < 0))
                {
                    item.NearestExpirationDate = expirationDate;
                }
            }

            // Изделия без партий (или с полностью распроданными партиями) показываем с нулевым остатком.
            var allProducts = await _db.QueryAsync(
                SqlResources.Get("Reports/AllProductsWithPhoto"));
            foreach (var product in allProducts)
            {
                var productId = ToInt(product["Id"]);
                if (grouped.ContainsKey(productId)) continue;
                var price = prices.TryGetValue(productId, out var p) ? p : (double?)null;
                grouped[productId] = new StockItemDto
                {
                    ProductTypeId = productId,
                    ProductName = ToStringOrEmpty(product["Name"]),
                    Unit = ToStringOrEmpty(product["Unit"]),
                    PhotoPath = ToStringOrEmpty(product["PhotoPath"]),
                    LatestPrice = price
                };
            }

            var items = grouped.Values
                .OrderBy(i => i.ProductName, StringComparer.CurrentCulture)
                .ToList();
            foreach (var item in items)
            {
                item.ReservedQuantity = reservedByProduct.TryGetValue(item.ProductTypeId, out var reservedQty)
                    ? reservedQty
                    : 0;
                item.FreeQuantity = Math.Max(0, item.Quantity - item.ReservedQuantity);
                item.EstimatedValue = item.Quantity * (item.LatestPrice ?? 0);
            }

            // На главной показываем нарастающим итогом: все продажи и расходы до выбранной даты включительно.
            var revenue = ToDouble(await _db.ScalarAsync(
                SqlResources.Get("Reports/Revenue"), dateText));
            var expenses = ToDouble(await _db.ScalarAsync(
                SqlResources.Get("Reports/Expenses"), dateText));
            var reserved = items.Sum(i => i.ReservedQuantity);

            return new DashboardDto
            {
                Date = dateText,
                Items = items,
                TotalUnits = items.Sum(i => i.Quantity),
                ReservedUnits = reserved,
                TotalFreeUnits = items.Sum(i => i.FreeQuantity),
                StockValue = items.Sum(i => i.EstimatedValue),
                ProductTypeCount = items.Count,
                TodayRevenue = revenue,
                TodayExpenses = expenses
            };
        }

        public async Task<StockReportDto> GetStockReportAsync(string dateValue = null)
        {
            var date = ResolveDate(dateValue);
            var dateText = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var rows = await _db.QueryAsync(SqlResources.Get("Reports/BatchStock"), dateText);

            var grouped = new Dictionary<string, StockReportRow>();
            var representedProductIds = new HashSet<int>();
            foreach (var row in rows)
            {
                var produced = ToInt(row["Produced"]);
                var sold = ToInt(row["Sold"]);
                var writtenOff = ToInt(row["WrittenOff"]);
                var remaining = produced - sold - writtenOff;
                if (remaining < 0) continue;

                var productId = ToInt(row["ProductTypeId"]);
                representedProductIds.Add(productId);
                var key = productId + "|" + ToStringOrEmpty(row["ProductionDate"]);
                if (!grouped.TryGetValue(key, out var item))
                {
                    item = new StockReportRow
                    {
                        ProductTypeId = productId,
                        ProductName = ToStringOrEmpty(row["ProductName"]),
                        Unit = ToStringOrEmpty(row["Unit"]),
                        ProductionDate = ToStringOrEmpty(row["ProductionDate"]),
                        ExpirationDate = ToStringOrEmpty(row["ExpirationDate"])
                    };
                    grouped[key] = item;
                }
                item.Produced += produced;
                item.Sold += sold;
                item.WrittenOff += writtenOff;
                item.Remaining += remaining;
                var expiration = ToStringOrEmpty(row["ExpirationDate"]);
                if (!string.IsNullOrEmpty(expiration) &&
                    (string.IsNullOrEmpty(item.ExpirationDate) ||
                     string.CompareOrdinal(expiration, item.ExpirationDate) < 0))
                {
                    item.ExpirationDate = expiration;
                }
            }

            // Виды без подходящих партий тоже попадают в отчёт с нулевым остатком.
            var allProducts = await _db.QueryAsync(
                SqlResources.Get("Reports/AllProducts"));
            foreach (var product in allProducts)
            {
                var productId = ToInt(product["Id"]);
                if (representedProductIds.Contains(productId)) continue;
                grouped[productId + "|"] = new StockReportRow
                {
                    ProductTypeId = productId,
                    ProductName = ToStringOrEmpty(product["Name"]),
                    Unit = ToStringOrEmpty(product["Unit"]),
                    ProductionDate = string.Empty,
                    ExpirationDate = string.Empty
                };
            }

            var result = grouped.Values
                .OrderBy(r => r.ProductName, StringComparer.CurrentCulture)
                .ThenBy(r => r.ProductionDate)
                .ToList();
            return new StockReportDto
            {
                Date = dateText,
                Rows = result,
                TotalRemaining = result.Sum(r => r.Remaining)
            };
        }

        public async Task<SalesReportDto> GetSalesReportAsync(string dateValue = null)
        {
            var date = ResolveDate(dateValue);
            var dateText = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var rows = await _db.QueryAsync(SqlResources.Get("Reports/Sales"), dateText);

            var result = new SalesReportDto { Date = dateText };
            foreach (var row in rows)
            {
                result.Rows.Add(new SalesReportRow
                {
                    Id = ToLong(row["Id"]),
                    SaleDate = ToStringOrEmpty(row["SaleDate"]),
                    ProductName = ToStringOrEmpty(row["ProductName"]),
                    Unit = ToStringOrEmpty(row["Unit"]),
                    Quantity = ToInt(row["Quantity"]),
                    PricePerUnit = ToDouble(row["PricePerUnit"]),
                    TotalAmount = ToDouble(row["TotalAmount"]),
                    CustomerName = ToStringOrEmpty(row["CustomerName"]),
                    Messenger = ToStringOrEmpty(row["Messenger"]),
                    ProductionDate = ToStringOrEmpty(row["ProductionDate"]),
                    Comment = ToStringOrEmpty(row["Comment"])
                });
            }

            result.Revenue = result.Rows.Sum(r => r.TotalAmount);
            result.UnitsSold = result.Rows.Sum(r => r.Quantity);
            result.Expenses = ToDouble(await _db.ScalarAsync(
                SqlResources.Get("Reports/Expenses"), dateText));
            return result;
        }

        private async Task<Dictionary<int, double>> LoadPricesAsync(string dateText)
        {
            var rows = await _db.QueryAsync(SqlResources.Get("Reports/Prices"), dateText);
            var prices = new Dictionary<int, double>();
            foreach (var row in rows)
            {
                var id = ToInt(row["ProductTypeId"]);
                if (!prices.ContainsKey(id)) prices[id] = ToDouble(row["PricePerUnit"]);
            }
            return prices;
        }

        private async Task<Dictionary<int, int>> LoadReservedByProductAsync(long? excludeOrderId)
        {
            var rows = await _db.QueryAsync(SqlResources.Get("Stock/ReservedByProduct"),
                excludeOrderId.HasValue ? (object)excludeOrderId.Value : DBNull.Value);
            var reserved = new Dictionary<int, int>();
            foreach (var row in rows)
            {
                reserved[ToInt(row["ProductTypeId"])] = ToInt(row["ReservedQuantity"]);
            }
            return reserved;
        }

        private static DateTime ResolveDate(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? DateTime.Today
                : SalesService.ParseDate(value, "дата отчёта");
        }

        private static int ToInt(object value) => Convert.ToInt32(value ?? 0, CultureInfo.InvariantCulture);
        private static long ToLong(object value) => Convert.ToInt64(value ?? 0, CultureInfo.InvariantCulture);
        private static double ToDouble(object value) => Convert.ToDouble(value ?? 0, CultureInfo.InvariantCulture);
        private static string ToStringOrEmpty(object value) => value?.ToString() ?? string.Empty;
    }
}
