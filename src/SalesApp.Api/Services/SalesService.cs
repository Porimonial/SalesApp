using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SalesApp.Data;

namespace SalesApp.Api.Services
{
    /// <summary>
    /// Оформление продажи: подбор цены на дату, списание остатков по дате производства
    /// и запись дохода. Все изменения выполняются в одной транзакции.
    /// </summary>
    public class SalesService
    {
        private readonly IDbProvider _db;
        private readonly StockService _stock;

        public SalesService(IDbProvider db, StockService stock)
        {
            _db = db;
            _stock = stock;
        }

        public Task<SaleResult> CreateAsync(SaleRequest request)
        {
            return _db.InTransactionAsync(session => CreateCoreAsync(session, request, null));
        }

        /// <summary>
        /// Переносит уже собранный заказ в продажу внутри транзакции заказа.
        /// Собственная бронь заказа при расчёте доступности не учитывается.
        /// </summary>
        internal Task<SaleResult> CreateForOrderAsync(
            IDbSession session, string saleDate, long customerId,
            List<OrderLineDto> lines, long orderId, string orderComment)
        {
            var request = new SaleRequest
            {
                SaleDate = saleDate,
                CustomerId = Convert.ToInt32(customerId, CultureInfo.InvariantCulture),
                Comment = orderComment,
                Items = lines.Select(l => new SaleItemRequest
                {
                    ProductTypeId = l.ProductTypeId,
                    Quantity = l.Quantity,
                    Comment = l.Comment
                }).ToList()
            };
            return CreateCoreAsync(session, request, orderId);
        }

        private async Task<SaleResult> CreateCoreAsync(IDbSession session, SaleRequest request, long? excludeOrderId)
        {
            if (request == null) throw new ApiException(400, "Пустой запрос продажи");
            var date = ParseDate(request.SaleDate, "дата продажи");
            var dateText = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            if (request.Items == null || request.Items.Count == 0)
            {
                throw new ApiException(400, "Добавьте хотя бы один вид изделия");
            }
            foreach (var item in request.Items)
            {
                if (item.ProductTypeId <= 0) throw new ApiException(400, "Не выбран вид изделия");
                if (item.Quantity <= 0) throw new ApiException(400, "Количество должно быть больше нуля");
            }

            long customerId;
            string customerName;

            if (request.NewCustomer != null &&
                !string.IsNullOrWhiteSpace(request.NewCustomer.FullName))
            {
                var fullName = request.NewCustomer.FullName.Trim();
                var messenger = (request.NewCustomer.Messenger ?? string.Empty).Trim();
                customerId = await session.InsertAsync(
                    SqlResources.Get("Customers/Insert"),
                    fullName, messenger);
                customerName = fullName;
            }
            else
            {
                customerId = request.CustomerId;
                if (customerId <= 0) throw new ApiException(400, "Выберите клиента или введите нового");
                var customers = await session.QueryAsync(
                    SqlResources.Get("Customers/Name"), customerId);
                if (customers.Count == 0) throw new ApiException(400, "Клиент не найден");
                customerName = Convert.ToString(customers[0]["FullName"]);
            }

            var result = new SaleResult
            {
                SaleDate = dateText,
                CustomerId = customerId,
                CustomerName = customerName
            };
            var sqlLog = new StringBuilder();

            // Если одно изделие добавлено несколькими строками, проверяем суммарное
            // количество, а не каждую строку отдельно — иначе можно продать больше остатка.
            var requestedTotals = request.Items
                .GroupBy(i => i.ProductTypeId)
                .ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));
            var checkedProducts = new HashSet<int>();

            foreach (var item in request.Items)
            {
                var productRows = await session.QueryAsync(
                    SqlResources.Get("Catalog/ProductInfo"), item.ProductTypeId);
                if (productRows.Count == 0)
                {
                    throw new ApiException(400, $"Вид изделия с Id {item.ProductTypeId} не найден");
                }
                var productName = Convert.ToString(productRows[0]["Name"]);
                var unit = Convert.ToString(productRows[0]["Unit"]);

                var priceRows = await session.QueryAsync(SqlResources.Get("Sales/LatestPriceWithId"),
                    item.ProductTypeId, dateText);
                if (priceRows.Count == 0)
                {
                    throw new ApiException(400, $"На дату {dateText} нет цены для изделия «{productName}». Добавьте цену в справочнике цен.");
                }
                var priceId = Convert.ToInt32(priceRows[0]["Id"], CultureInfo.InvariantCulture);
                var price = Convert.ToDouble(priceRows[0]["PricePerUnit"], CultureInfo.InvariantCulture);

                var batchRows = await session.QueryAsync(
                    SqlResources.Get("Stock/BatchAvailability"), item.ProductTypeId, dateText, dateText);
                var available = batchRows
                    .Select(StockService.MapBatch)
                    .Where(row => row.Remaining > 0)
                    .ToList();

                if (checkedProducts.Add(item.ProductTypeId))
                {
                    var reserved = await _stock.ReservedAsync(session, item.ProductTypeId, excludeOrderId);
                    var totalAvailable = available.Sum(row => row.Remaining) - reserved;
                    var totalRequested = requestedTotals[item.ProductTypeId];
                    if (totalAvailable < totalRequested)
                    {
                        throw new ApiException(400,
                            $"Недостаточно остатков изделия «{productName}» на {dateText}: доступно {totalAvailable}, запрошено {totalRequested}");
                    }
                }

                var lineComment = (item.Comment ?? string.Empty).Trim();
                var orderComment = (request.Comment ?? string.Empty).Trim();
                var comment = string.IsNullOrEmpty(lineComment)
                    ? orderComment
                    : string.IsNullOrEmpty(orderComment) ? lineComment : lineComment + "; " + orderComment;

                var need = item.Quantity;
                foreach (var batch in available)
                {
                    if (need <= 0) break;
                    var take = Math.Min(need, batch.Remaining);
                    var amount = take * price;
                    var sql = SqlResources.Get("Sales/Insert");
                    var saleId = await session.InsertAsync(sql,
                        dateText, item.ProductTypeId, take, unit, customerId, priceId, amount, batch.Id, comment);

                    result.Lines.Add(new SaleLineResult
                    {
                        SaleId = saleId,
                        ProductTypeId = item.ProductTypeId,
                        ProductName = productName,
                        BatchId = batch.Id,
                        ProductionDate = batch.ProductionDate,
                        Quantity = take,
                        PricePerUnit = price,
                        TotalAmount = amount,
                        Comment = comment
                    });
                    result.TotalRevenue += amount;
                    need -= take;
                    sqlLog.AppendLine(sql);
                }
            }

            result.Sql = sqlLog.ToString();
            return result;
        }

        public async Task<int> DeleteAsync(long id)
        {
            var affected = await _db.ExecuteAsync(SqlResources.Get("Sales/Delete"), id);
            if (affected == 0) throw new ApiException(404, "Продажа не найдена");
            return affected;
        }

        internal static DateTime ParseDate(string value, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value)) throw new ApiException(400, $"Укажите: {fieldName}");
            if (!DateTime.TryParseExact(value.Trim().Substring(0, Math.Min(10, value.Trim().Length)),
                    "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                throw new ApiException(400, $"Некорректный формат поля '{fieldName}': ожидается ГГГГ-ММ-ДД");
            }
            return date;
        }
    }
}
