using System;
using System.Collections.Generic;
using System.Linq;

namespace SalesApp.Data
{
    /// <summary>
    /// Описание реляционной структуры БД. Используется провайдером при создании схемы
    /// и сервисом для проверки имён таблиц/полей в динамических SQL-запросах.
    /// </summary>
    public static class DbSchema
    {
        public sealed class Column
        {
            public Column(string name, string type, bool required = false)
            {
                Name = name;
                Type = type;
                Required = required;
            }

            public string Name { get; }
            public string Type { get; }
            public bool Required { get; }
        }

        public sealed class Table
        {
            public Table(string name, string primaryKey, params Column[] columns)
            {
                Name = name;
                PrimaryKey = primaryKey;
                Columns = columns;
            }

            public string Name { get; }
            public string PrimaryKey { get; }
            public Column[] Columns { get; }
        }

        public static readonly Table[] Tables =
        {
            new Table("ProductTypes", "Id",
                new Column("Name", "TEXT", true),
                new Column("Unit", "TEXT"),
                new Column("Kbju", "TEXT"),
                new Column("Recipe", "TEXT"),
                new Column("PhotoPath", "TEXT")),
            new Table("ProductItems", "Id",
                new Column("ProductTypeId", "INTEGER", true),
                new Column("Unit", "TEXT"),
                new Column("Quantity", "INTEGER", true),
                new Column("ProductionDate", "TEXT", true),
                new Column("ExpirationDate", "TEXT")),
            new Table("Customers", "Id",
                new Column("FullName", "TEXT", true),
                new Column("Messenger", "TEXT")),
            new Table("Prices", "Id",
                new Column("ProductTypeId", "INTEGER", true),
                new Column("PricePerUnit", "REAL", true),
                new Column("Date", "TEXT", true)),
            new Table("Sales", "Id",
                new Column("SaleDate", "TEXT", true),
                new Column("ProductTypeId", "INTEGER", true),
                new Column("Quantity", "INTEGER", true),
                new Column("Unit", "TEXT"),
                new Column("CustomerId", "INTEGER", true),
                new Column("PriceId", "INTEGER", true),
                new Column("TotalAmount", "REAL", true),
                new Column("BatchId", "INTEGER"),
                new Column("Comment", "TEXT")),
            new Table("RecipeOptions", "Id",
                new Column("ProductTypeId", "INTEGER", true),
                new Column("Name", "TEXT", true),
                new Column("Description", "TEXT")),
            new Table("IngredientExpenses", "Id",
                new Column("Date", "TEXT", true),
                new Column("Name", "TEXT", true),
                new Column("Quantity", "REAL"),
                new Column("Unit", "TEXT"),
                new Column("Amount", "REAL", true),
                new Column("PhotoPath", "TEXT")),
            new Table("Orders", "Id",
                new Column("OrderDate", "TEXT", true),
                new Column("CustomerId", "INTEGER", true),
                new Column("Comment", "TEXT"),
                new Column("TotalAmount", "REAL", true),
                new Column("Status", "TEXT", true),
                new Column("CompletedDate", "TEXT")),
            new Table("OrderItems", "Id",
                new Column("OrderId", "INTEGER", true),
                new Column("ProductTypeId", "INTEGER", true),
                new Column("Quantity", "INTEGER", true),
                new Column("Unit", "TEXT"),
                new Column("PricePerUnit", "REAL", true),
                new Column("TotalAmount", "REAL", true),
                new Column("Comment", "TEXT")),
            new Table("WriteOffs", "Id",
                new Column("Date", "TEXT", true),
                new Column("ProductTypeId", "INTEGER", true),
                new Column("BatchId", "INTEGER"),
                new Column("Quantity", "INTEGER", true),
                new Column("Unit", "TEXT"),
                new Column("Comment", "TEXT"))
        };

        public static Table GetTable(string name)
        {
            return Tables.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        public static bool HasColumn(string tableName, string columnName)
        {
            var table = GetTable(tableName);
            if (table == null) return false;
            if (string.Equals(columnName, table.PrimaryKey, StringComparison.OrdinalIgnoreCase)) return true;
            return table.Columns.Any(c => string.Equals(c.Name, columnName, StringComparison.OrdinalIgnoreCase));
        }

        public static string CanonicalColumn(string tableName, string columnName)
        {
            var table = GetTable(tableName);
            if (table == null) return columnName;
            if (string.Equals(columnName, table.PrimaryKey, StringComparison.OrdinalIgnoreCase)) return table.PrimaryKey;
            return table.Columns.FirstOrDefault(c => string.Equals(c.Name, columnName, StringComparison.OrdinalIgnoreCase))?.Name ?? columnName;
        }

    }
}
