using System.Collections.Generic;
using System.Text.Json;

namespace SalesApp.Api.Services
{
    /// <summary>
    /// Универсальный JSON от формы ввода: имя таблицы, операция и значения полей.
    /// </summary>
    public class MutationRequest
    {
        public string TableName { get; set; }
        public string Operation { get; set; }
        public Dictionary<string, JsonElement> Values { get; set; } = new Dictionary<string, JsonElement>();
        public Dictionary<string, JsonElement> Where { get; set; } = new Dictionary<string, JsonElement>();
    }

    public class MutationResult
    {
        public string TableName { get; set; }
        public string Operation { get; set; }
        public long? InsertedId { get; set; }
        public int RowsAffected { get; set; }
        public string Sql { get; set; }
    }

    public class NewCustomerRequest
    {
        public string FullName { get; set; }
        public string Messenger { get; set; }
    }

    public class SaleItemRequest
    {
        public int ProductTypeId { get; set; }
        public int Quantity { get; set; }
        public string Comment { get; set; }
    }

    public class SaleRequest
    {
        public string SaleDate { get; set; }
        public int CustomerId { get; set; }
        public NewCustomerRequest NewCustomer { get; set; }
        public string Comment { get; set; }
        public List<SaleItemRequest> Items { get; set; } = new List<SaleItemRequest>();
    }

    public class SaleLineResult
    {
        public int ProductTypeId { get; set; }
        public string ProductName { get; set; }
        public int BatchId { get; set; }
        public string ProductionDate { get; set; }
        public int Quantity { get; set; }
        public double PricePerUnit { get; set; }
        public double TotalAmount { get; set; }
        public string Comment { get; set; }
        public long SaleId { get; set; }
    }

    public class SaleResult
    {
        public string SaleDate { get; set; }
        public long CustomerId { get; set; }
        public string CustomerName { get; set; }
        public List<SaleLineResult> Lines { get; set; } = new List<SaleLineResult>();
        public double TotalRevenue { get; set; }
        public string Sql { get; set; }
    }

    public class OrderItemRequest
    {
        public int ProductTypeId { get; set; }
        public int Quantity { get; set; }
        public string Comment { get; set; }
    }

    public class OrderRequest
    {
        public string OrderDate { get; set; }
        public int CustomerId { get; set; }
        public NewCustomerRequest NewCustomer { get; set; }
        public string Comment { get; set; }
        public List<OrderItemRequest> Items { get; set; } = new List<OrderItemRequest>();
    }

    public class OrderLineDto
    {
        public long Id { get; set; }
        public int ProductTypeId { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public string Unit { get; set; }
        public double PricePerUnit { get; set; }
        public double TotalAmount { get; set; }
        public string Comment { get; set; }
        public int AvailableUnits { get; set; }
        public int Shortage { get; set; }
    }

    public class OrderDto
    {
        public long Id { get; set; }
        public string OrderDate { get; set; }
        public long CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string Messenger { get; set; }
        public string Comment { get; set; }
        public double TotalAmount { get; set; }
        public string Status { get; set; }
        public string CompletedDate { get; set; }
        public List<OrderLineDto> Lines { get; set; } = new List<OrderLineDto>();
    }

    public class WriteOffRequest
    {
        public string Date { get; set; }
        public int ProductTypeId { get; set; }
        public int Quantity { get; set; }
        public string Comment { get; set; }
    }

    public class WriteOffLineDto
    {
        public long Id { get; set; }
        public string Date { get; set; }
        public int ProductTypeId { get; set; }
        public string ProductName { get; set; }
        public int BatchId { get; set; }
        public string ProductionDate { get; set; }
        public int Quantity { get; set; }
        public string Unit { get; set; }
        public string Comment { get; set; }
    }

    public class WriteOffResult
    {
        public long Id { get; set; }
        public string Date { get; set; }
        public int Quantity { get; set; }
        public List<WriteOffLineDto> Lines { get; set; } = new List<WriteOffLineDto>();
    }

    public class ExpenseRecognitionLine
    {
        public string Name { get; set; }
        public double Quantity { get; set; } = 1;
        public string Unit { get; set; } = "шт.";
        public double Amount { get; set; }
        public string RawText { get; set; }
    }

    public class ExpenseRecognitionResult
    {
        public string PhotoPath { get; set; }
        public string RawText { get; set; }
        public List<ExpenseRecognitionLine> Lines { get; set; } = new List<ExpenseRecognitionLine>();
    }

    public class StockItemDto
    {
        public int ProductTypeId { get; set; }
        public string ProductName { get; set; }
        public string Unit { get; set; }
        public string PhotoPath { get; set; }
        public int Quantity { get; set; }
        public int ReservedQuantity { get; set; }
        public int FreeQuantity { get; set; }
        public string EarliestProductionDate { get; set; }
        public string NearestExpirationDate { get; set; }
        public double? LatestPrice { get; set; }
        public double EstimatedValue { get; set; }
    }

    public class DashboardDto
    {
        public string Date { get; set; }
        public List<StockItemDto> Items { get; set; } = new List<StockItemDto>();
        public int TotalUnits { get; set; }
        public int ReservedUnits { get; set; }
        public int TotalFreeUnits { get; set; }
        public double StockValue { get; set; }
        public int ProductTypeCount { get; set; }
        public double TodayRevenue { get; set; }
        public double TodayExpenses { get; set; }
        public double TodayProfit => TodayRevenue - TodayExpenses;
    }

    public class StockReportRow
    {
        public int ProductTypeId { get; set; }
        public string ProductName { get; set; }
        public string Unit { get; set; }
        public string ProductionDate { get; set; }
        public string ExpirationDate { get; set; }
        public int Produced { get; set; }
        public int Sold { get; set; }
        public int WrittenOff { get; set; }
        public int Remaining { get; set; }
    }

    public class StockReportDto
    {
        public string Date { get; set; }
        public List<StockReportRow> Rows { get; set; } = new List<StockReportRow>();
        public int TotalRemaining { get; set; }
    }

    public class SalesReportRow
    {
        public long Id { get; set; }
        public string SaleDate { get; set; }
        public string ProductName { get; set; }
        public string Unit { get; set; }
        public int Quantity { get; set; }
        public double PricePerUnit { get; set; }
        public double TotalAmount { get; set; }
        public string CustomerName { get; set; }
        public string Messenger { get; set; }
        public string ProductionDate { get; set; }
        public string Comment { get; set; }
    }

    public class SalesReportDto
    {
        public string Date { get; set; }
        public List<SalesReportRow> Rows { get; set; } = new List<SalesReportRow>();
        public double Revenue { get; set; }
        public double Expenses { get; set; }
        public double Profit => Revenue - Expenses;
        public int UnitsSold { get; set; }
    }
}
