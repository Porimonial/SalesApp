using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using SalesApp.Data;

namespace SalesApp.Api.Services
{
    /// <summary>
    /// Заказы резервируют товары в остатках, но не создают выручку.
    /// Кнопка «Готово» переносит заказ в продажу и списывает остатки.
    /// </summary>
    public class OrderService
    {
        private readonly IDbProvider _db;
        private readonly StockService _stock;
        private readonly SalesService _sales;

        public OrderService(IDbProvider db, StockService stock, SalesService sales)
        {
            _db = db;
            _stock = stock;
            _sales = sales;
        }

        public async Task<OrderDto> CreateAsync(OrderRequest request)
        {
            if (request == null) throw new ApiException(400, "Пустой запрос заказа");
            var date = SalesService.ParseDate(request.OrderDate, "дата заказа");
            var dateText = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (request.Items == null || request.Items.Count == 0)
                throw new ApiException(400, "Добавьте хотя бы одну позицию заказа");

            return await _db.InTransactionAsync(async session =>
            {
                var customer = await ResolveCustomerAsync(session, request);
                var prepared = await PrepareItemsAsync(session, request.Items, dateText);
                var total = prepared.Sum(line => line.Amount);

                var orderId = await session.InsertAsync(SqlResources.Get("Orders/Insert"),
                    dateText, customer.CustomerId, request.Comment ?? string.Empty, total);
                await InsertLinesAsync(session, orderId, prepared);

                return BuildDto(orderId, dateText, customer, request.Comment, total, "reserved", prepared);
            });
        }

        /// <summary>
        /// Изменение черновика до выполнения заказа. Позиции заменяются целиком,
        /// цена пересчитывается по дате заказа, бронь пересчитывается при чтении списка.
        /// </summary>
        public async Task<OrderDto> UpdateAsync(long orderId, OrderRequest request)
        {
            if (request == null) throw new ApiException(400, "Пустой запрос заказа");
            var date = SalesService.ParseDate(request.OrderDate, "дата заказа");
            var dateText = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (request.Items == null || request.Items.Count == 0)
                throw new ApiException(400, "Добавьте хотя бы одну позицию заказа");

            return await _db.InTransactionAsync(async session =>
            {
                var statusRows = await session.QueryAsync(SqlResources.Get("Orders/GetStatus"), orderId);
                if (statusRows.Count == 0) throw new ApiException(404, "Заказ не найден");
                if (StringComparer.Ordinal.Equals(statusRows[0]["Status"]?.ToString(), "completed"))
                    throw new ApiException(400, "Заказ уже выполнен — изменить его нельзя");

                var customer = await ResolveCustomerAsync(session, request);
                var prepared = await PrepareItemsAsync(session, request.Items, dateText);
                var total = prepared.Sum(line => line.Amount);

                var affected = await session.ExecuteAsync(SqlResources.Get("Orders/Update"),
                    orderId, dateText, customer.CustomerId, request.Comment ?? string.Empty, total);
                if (affected == 0)
                    throw new ApiException(400, "Заказ уже выполнен — изменить его нельзя");

                await session.ExecuteAsync(SqlResources.Get("Orders/DeleteItems"), orderId);
                await InsertLinesAsync(session, orderId, prepared);

                return BuildDto(orderId, dateText, customer, request.Comment, total, "reserved", prepared);
            });
        }

        private async Task<(long CustomerId, string CustomerName, string Messenger)> ResolveCustomerAsync(
            IDbSession session, OrderRequest request)
        {
            if (request.NewCustomer != null && !string.IsNullOrWhiteSpace(request.NewCustomer.FullName))
            {
                var customerName = request.NewCustomer.FullName.Trim();
                var messenger = (request.NewCustomer.Messenger ?? string.Empty).Trim();
                var customerId = await session.InsertAsync(
                    SqlResources.Get("Customers/Insert"), customerName, messenger);
                return (customerId, customerName, messenger);
            }

            var existingId = request.CustomerId;
            if (existingId <= 0) throw new ApiException(400, "Выберите клиента или введите нового");
            var customers = await session.QueryAsync(SqlResources.Get("Customers/Info"), existingId);
            if (customers.Count == 0) throw new ApiException(400, "Клиент не найден");
            return (existingId,
                customers[0]["FullName"]?.ToString() ?? string.Empty,
                customers[0]["Messenger"]?.ToString() ?? string.Empty);
        }

        private async Task<List<(OrderItemRequest Source, int ProductTypeId, string Name, string Unit, double Price, double Amount)>> PrepareItemsAsync(
            IDbSession session, List<OrderItemRequest> items, string dateText)
        {
            var prepared = new List<(OrderItemRequest Source, int ProductTypeId, string Name, string Unit, double Price, double Amount)>();

            foreach (var item in items)
            {
                if (item.ProductTypeId <= 0 || item.Quantity <= 0)
                    throw new ApiException(400, "Для каждой позиции укажите изделие и количество больше нуля");

                var products = await session.QueryAsync(
                    SqlResources.Get("Catalog/ProductInfo"), item.ProductTypeId);
                if (products.Count == 0)
                    throw new ApiException(400, $"Вид изделия с Id {item.ProductTypeId} не найден");

                var priceRows = await session.QueryAsync(SqlResources.Get("Orders/LatestPrice"),
                    item.ProductTypeId, dateText);
                if (priceRows.Count == 0)
                    throw new ApiException(400, "Нет цены на дату заказа для выбранного изделия");

                var price = Convert.ToDouble(priceRows[0]["PricePerUnit"], CultureInfo.InvariantCulture);
                prepared.Add((item, item.ProductTypeId,
                    products[0]["Name"]?.ToString() ?? string.Empty,
                    products[0]["Unit"]?.ToString() ?? "штуки",
                    price, item.Quantity * price));
            }

            return prepared;
        }

        private static async Task InsertLinesAsync(IDbSession session, long orderId,
            List<(OrderItemRequest Source, int ProductTypeId, string Name, string Unit, double Price, double Amount)> prepared)
        {
            foreach (var line in prepared)
            {
                await session.InsertAsync(SqlResources.Get("Orders/InsertItem"),
                    orderId, line.ProductTypeId, line.Source.Quantity, line.Unit,
                    line.Price, line.Amount, line.Source.Comment ?? string.Empty);
            }
        }

        private static OrderDto BuildDto(long orderId, string dateText,
            (long CustomerId, string CustomerName, string Messenger) customer,
            string comment, double total, string status,
            List<(OrderItemRequest Source, int ProductTypeId, string Name, string Unit, double Price, double Amount)> prepared)
        {
            return new OrderDto
            {
                Id = orderId,
                OrderDate = dateText,
                CustomerId = customer.CustomerId,
                CustomerName = customer.CustomerName,
                Messenger = customer.Messenger,
                Comment = comment ?? string.Empty,
                TotalAmount = total,
                Status = status,
                Lines = prepared.Select((line, index) => new OrderLineDto
                {
                    Id = index + 1,
                    ProductTypeId = line.ProductTypeId,
                    ProductName = line.Name,
                    Quantity = line.Source.Quantity,
                    Unit = line.Unit,
                    PricePerUnit = line.Price,
                    TotalAmount = line.Amount,
                    Comment = line.Source.Comment ?? string.Empty
                }).ToList()
            };
        }

        public async Task<List<OrderDto>> ListAsync()
        {
            var rows = await _db.QueryAsync(SqlResources.Get("Orders/List"));
            var lines = await _db.QueryAsync(SqlResources.Get("Orders/ListItems"));

            var result = new List<OrderDto>();
            foreach (var row in rows)
            {
                var order = new OrderDto
                {
                    Id = Convert.ToInt64(row["Id"], CultureInfo.InvariantCulture),
                    OrderDate = row["OrderDate"]?.ToString() ?? string.Empty,
                    CustomerId = Convert.ToInt64(row["CustomerId"], CultureInfo.InvariantCulture),
                    CustomerName = row["CustomerName"]?.ToString() ?? string.Empty,
                    Messenger = row["Messenger"]?.ToString() ?? string.Empty,
                    Comment = row["Comment"]?.ToString() ?? string.Empty,
                    TotalAmount = Convert.ToDouble(row["TotalAmount"], CultureInfo.InvariantCulture),
                    Status = row["Status"]?.ToString() ?? string.Empty,
                    CompletedDate = row["CompletedDate"]?.ToString() ?? string.Empty
                };
                result.Add(order);
            }

            var byId = result.ToDictionary(o => o.Id);
            foreach (var line in lines)
            {
                var orderId = Convert.ToInt64(line["OrderId"], CultureInfo.InvariantCulture);
                if (!byId.TryGetValue(orderId, out var order)) continue;
                order.Lines.Add(new OrderLineDto
                {
                    Id = Convert.ToInt64(line["Id"], CultureInfo.InvariantCulture),
                    ProductTypeId = Convert.ToInt32(line["ProductTypeId"], CultureInfo.InvariantCulture),
                    ProductName = line["ProductName"]?.ToString() ?? string.Empty,
                    Quantity = Convert.ToInt32(line["Quantity"], CultureInfo.InvariantCulture),
                    Unit = line["Unit"]?.ToString() ?? string.Empty,
                    PricePerUnit = Convert.ToDouble(line["PricePerUnit"], CultureInfo.InvariantCulture),
                    TotalAmount = Convert.ToDouble(line["TotalAmount"], CultureInfo.InvariantCulture),
                    Comment = line["Comment"]?.ToString() ?? string.Empty
                });
            }

            // Для черновиков показываем, сколько не хватает до выполнения заказа.
            // Одно изделие может быть добавлено несколькими строками, поэтому остаток
            // распределяем последовательно, а не считаем его заново для каждой строки.
            foreach (var order in result.Where(o => o.Status == "reserved"))
            {
                var freeByProduct = new Dictionary<int, int>();
                foreach (var group in order.Lines.GroupBy(l => l.ProductTypeId))
                {
                    freeByProduct[group.Key] =
                        await _stock.AvailableAsync(group.Key, order.OrderDate, order.Id);
                }

                foreach (var line in order.Lines)
                {
                    var free = freeByProduct[line.ProductTypeId];
                    line.AvailableUnits = Math.Max(0, free);
                    line.Shortage = Math.Max(0, line.Quantity - free);
                    freeByProduct[line.ProductTypeId] = Math.Max(0, free - line.Quantity);
                }
            }
            return result;
        }

        public Task<SaleResult> CompleteAsync(long orderId)
        {
            return _db.InTransactionAsync(async session =>
            {
                var rows = await session.QueryAsync(SqlResources.Get("Orders/GetForCompletion"), orderId);
                if (rows.Count == 0) throw new ApiException(404, "Заказ не найден");
                if (StringComparer.Ordinal.Equals(rows[0]["Status"]?.ToString(), "completed"))
                    throw new ApiException(400, "Заказ уже перенесён в продажу");

                var lines = (await session.QueryAsync(SqlResources.Get("Orders/GetLinesForCompletion"), orderId))
                    .Select(row => new OrderLineDto
                    {
                        ProductTypeId = Convert.ToInt32(row["ProductTypeId"], CultureInfo.InvariantCulture),
                        Quantity = Convert.ToInt32(row["Quantity"], CultureInfo.InvariantCulture),
                        Unit = row["Unit"]?.ToString() ?? string.Empty,
                        PricePerUnit = Convert.ToDouble(row["PricePerUnit"], CultureInfo.InvariantCulture),
                        TotalAmount = Convert.ToDouble(row["TotalAmount"], CultureInfo.InvariantCulture),
                        Comment = row["Comment"]?.ToString() ?? string.Empty
                    }).ToList();
                if (lines.Count == 0) throw new ApiException(400, "В заказе нет позиций");

                var saleDate = rows[0]["OrderDate"]?.ToString() ?? string.Empty;
                var customerId = Convert.ToInt64(rows[0]["CustomerId"], CultureInfo.InvariantCulture);
                var orderComment = rows[0]["Comment"]?.ToString() ?? string.Empty;
                var sale = await _sales.CreateForOrderAsync(
                    session, saleDate, customerId, lines, orderId, orderComment);

                await session.ExecuteAsync(SqlResources.Get("Orders/Complete"),
                    orderId, DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                return sale;
            });
        }

        public Task<int> CancelAsync(long orderId)
        {
            return _db.InTransactionAsync(async session =>
            {
                var rows = await session.QueryAsync(SqlResources.Get("Orders/GetStatus"), orderId);
                if (rows.Count == 0) throw new ApiException(404, "Заказ не найден");
                if (StringComparer.Ordinal.Equals(rows[0]["Status"]?.ToString(), "completed"))
                    throw new ApiException(400, "Заказ уже перенесён в продажу — отмена невозможна");
                await session.ExecuteAsync(SqlResources.Get("Orders/DeleteItems"), orderId);
                return await session.ExecuteAsync(SqlResources.Get("Orders/Delete"), orderId);
            });
        }
    }
}
