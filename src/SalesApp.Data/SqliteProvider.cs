using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace SalesApp.Data
{
    /// <summary>
    /// Реализация провайдера для SQLite. Содержит только работу с БД,
    /// не знает о бизнес-логике сервисаучёта продаж.
    /// </summary>
    public sealed class SqliteProvider : IDbProvider
    {
        private readonly string _connectionString;

        public SqliteProvider(string connectionString)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));

            var builder = new SqliteConnectionStringBuilder(_connectionString);
            var file = builder.DataSource;
            if (!string.IsNullOrWhiteSpace(file) && file != ":memory:")
            {
                var fullPath = Path.GetFullPath(file);
                var directory = Path.GetDirectoryName(fullPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }
            }
        }

        private SqliteConnection Open()
        {
            var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using (var pragma = connection.CreateCommand())
            {
                pragma.CommandText = SqlResources.Get("Schema/ForeignKeysOn");
                pragma.ExecuteNonQuery();
            }
            return connection;
        }

        public async Task InitializeAsync()
        {
            using (var connection = Open())
            {
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = SqlResources.Get("Schema/CreateTables");
                    await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                }
                await EnsureColumnAsync(connection, "Sales", "Comment", "TEXT NOT NULL DEFAULT ''")
                    .ConfigureAwait(false);
                await EnsureColumnAsync(connection, "IngredientExpenses", "PhotoPath", "TEXT NOT NULL DEFAULT ''")
                    .ConfigureAwait(false);
                await SeedAsync(connection).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Добавляет новое поле в уже существующую базу, если его ещё нет.
        /// </summary>
        private static async Task EnsureColumnAsync(
            SqliteConnection connection, string tableName, string columnName, string definition)
        {
            using (var check = connection.CreateCommand())
            {
                check.CommandText = SqlResources.Get("Schema/TableInfo", tableName);
                using (var reader = await check.ExecuteReaderAsync().ConfigureAwait(false))
                {
                    while (await reader.ReadAsync().ConfigureAwait(false))
                    {
                        if (string.Equals(reader["name"]?.ToString(), columnName, StringComparison.OrdinalIgnoreCase))
                        {
                            return;
                        }
                    }
                }
            }

            using (var add = connection.CreateCommand())
            {
                add.CommandText = SqlResources.Get("Schema/AddColumn", tableName, columnName, definition);
                await add.ExecuteNonQueryAsync().ConfigureAwait(false);
            }
        }

        private static async Task SeedAsync(SqliteConnection connection)
        {
            // Начальные данные загружаются только в пустую базу: правки пользователя
            // (переименования, удаления) не должны воссоздаваться при каждом запуске.
            using (var check = connection.CreateCommand())
            {
                check.CommandText = SqlResources.Get("Provider/Count", "ProductTypes");
                var count = Convert.ToInt32(await check.ExecuteScalarAsync().ConfigureAwait(false));
                if (count > 0) return;
            }

            var priceDate = SeedData.PriceDate;

            foreach (var product in SeedData.Products)
            {
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = SqlResources.Get("Seed/ProductType");
                    command.Parameters.AddWithValue("@name", product.Name);
                    command.Parameters.AddWithValue("@unit", product.Unit);
                    command.Parameters.AddWithValue("@kbju", product.Kbju);
                    command.Parameters.AddWithValue("@recipe", product.Recipe);
                    await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                }

                using (var command = connection.CreateCommand())
                {
                    command.CommandText = SqlResources.Get("Seed/Price");
                    command.Parameters.AddWithValue("@price", product.Price);
                    command.Parameters.AddWithValue("@date", priceDate);
                    command.Parameters.AddWithValue("@name", product.Name);
                    await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                }

                foreach (var option in product.Options)
                {
                    using (var command = connection.CreateCommand())
                    {
                        command.CommandText = SqlResources.Get("Seed/RecipeOption");
                        command.Parameters.AddWithValue("@product", product.Name);
                        command.Parameters.AddWithValue("@name", option);
                        await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                    }
                }
            }

            foreach (var sale in SeedData.Sales)
            {
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = SqlResources.Get("Seed/Customer");
                    command.Parameters.AddWithValue("@name", sale.CustomerName);
                    command.Parameters.AddWithValue("@messenger", sale.Messenger ?? string.Empty);
                    await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                }
            }

            foreach (var sale in SeedData.Sales)
            {
                var product = Array.Find(SeedData.Products, p => p.Name == sale.ProductName);
                if (product == null) continue;

                using (var command = connection.CreateCommand())
                {
                    command.CommandText = SqlResources.Get("Seed/Sale");
                    command.Parameters.AddWithValue("@date", sale.Date);
                    command.Parameters.AddWithValue("@product", sale.ProductName);
                    command.Parameters.AddWithValue("@quantity", sale.Quantity);
                    command.Parameters.AddWithValue("@customer", sale.CustomerName);
                    command.Parameters.AddWithValue("@priceDate", priceDate);
                    command.Parameters.AddWithValue("@amount", (double)sale.Quantity * (double)product.Price);
                    await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                }
            }

            using (var check = connection.CreateCommand())
            {
                check.CommandText = SqlResources.Get("Provider/Count", "ProductItems");
                var count = Convert.ToInt32(await check.ExecuteScalarAsync().ConfigureAwait(false));
                if (count > 0)
                {
                    return;
                }
            }

            foreach (var stock in SeedData.StockItems)
            {
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = SqlResources.Get("Seed/ProductItem");
                    command.Parameters.AddWithValue("@quantity", stock.Quantity);
                    command.Parameters.AddWithValue("@production", stock.ProductionDate);
                    command.Parameters.AddWithValue("@expiration", stock.ExpirationDate);
                    command.Parameters.AddWithValue("@name", stock.ProductName);
                    await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                }
            }
        }

        public Task<IReadOnlyList<Dictionary<string, object>>> QueryAsync(string sql, params object[] parameters)
        {
            return ExecuteWithConnectionAsync(connection => ReadAsync(connection, sql, parameters));
        }

        public Task<object> ScalarAsync(string sql, params object[] parameters)
        {
            return ExecuteWithConnectionAsync(async connection =>
            {
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    AddParameters(command, parameters);
                    var value = await command.ExecuteScalarAsync().ConfigureAwait(false);
                    return value is DBNull ? null : value;
                }
            });
        }

        public Task<int> ExecuteAsync(string sql, params object[] parameters)
        {
            return ExecuteWithConnectionAsync(async connection =>
            {
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    AddParameters(command, parameters);
                    return await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                }
            });
        }

        public Task<long> InsertAsync(string sql, params object[] parameters)
        {
            return ExecuteWithConnectionAsync(async connection =>
            {
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = SqlResources.Get("Provider/InsertReturningId", sql);
                    AddParameters(command, parameters);
                    var value = await command.ExecuteScalarAsync().ConfigureAwait(false);
                    return Convert.ToInt64(value);
                }
            });
        }

        public async Task<T> InTransactionAsync<T>(Func<IDbSession, Task<T>> work)
        {
            using (var connection = Open())
            {
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var session = new SqliteSession(connection, transaction);
                        var result = await work(session).ConfigureAwait(false);
                        transaction.Commit();
                        return result;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        private async Task<T> ExecuteWithConnectionAsync<T>(Func<SqliteConnection, Task<T>> work)
        {
            using (var connection = Open())
            {
                return await work(connection).ConfigureAwait(false);
            }
        }

        private static async Task<IReadOnlyList<Dictionary<string, object>>> ReadAsync(
            SqliteConnection connection, string sql, object[] parameters)
        {
            var result = new List<Dictionary<string, object>>();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = sql;
                AddParameters(command, parameters);
                using (var reader = await command.ExecuteReaderAsync().ConfigureAwait(false))
                {
                    while (await reader.ReadAsync().ConfigureAwait(false))
                    {
                        var row = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                        for (var i = 0; i < reader.FieldCount; i++)
                        {
                            var value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                            row[reader.GetName(i)] = value;
                        }
                        result.Add(row);
                    }
                }
            }
            return result;
        }

        private static void AddParameters(SqliteCommand command, object[] parameters)
        {
            for (var i = 0; i < parameters.Length; i++)
            {
                var value = parameters[i];
                if (value is DateTime dateTime)
                {
                    value = dateTime.ToString("yyyy-MM-dd");
                }
                else if (value is bool flag)
                {
                    value = flag ? 1 : 0;
                }
                else if (value is decimal decimalValue)
                {
                    value = (double)decimalValue;
                }
                command.Parameters.AddWithValue("@p" + i, value ?? DBNull.Value);
            }
        }

        private sealed class SqliteSession : IDbSession
        {
            private readonly SqliteConnection _connection;
            private readonly SqliteTransaction _transaction;

            public SqliteSession(SqliteConnection connection, SqliteTransaction transaction)
            {
                _connection = connection;
                _transaction = transaction;
            }

            private SqliteCommand CreateCommand(string sql, object[] parameters)
            {
                var command = _connection.CreateCommand();
                command.Transaction = _transaction;
                command.CommandText = sql;
                AddParameters(command, parameters);
                return command;
            }

            public async Task<IReadOnlyList<Dictionary<string, object>>> QueryAsync(string sql, params object[] parameters)
            {
                var result = new List<Dictionary<string, object>>();
                using (var command = CreateCommand(sql, parameters))
                using (var reader = await command.ExecuteReaderAsync().ConfigureAwait(false))
                {
                    while (await reader.ReadAsync().ConfigureAwait(false))
                    {
                        var row = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                        for (var i = 0; i < reader.FieldCount; i++)
                        {
                            row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                        }
                        result.Add(row);
                    }
                }
                return result;
            }

            public async Task<object> ScalarAsync(string sql, params object[] parameters)
            {
                using (var command = CreateCommand(sql, parameters))
                {
                    var value = await command.ExecuteScalarAsync().ConfigureAwait(false);
                    return value is DBNull ? null : value;
                }
            }

            public async Task<int> ExecuteAsync(string sql, params object[] parameters)
            {
                using (var command = CreateCommand(sql, parameters))
                {
                    return await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                }
            }

            public async Task<long> InsertAsync(string sql, params object[] parameters)
            {
                using (var command = CreateCommand(SqlResources.Get("Provider/InsertReturningId", sql), parameters))
                {
                    return Convert.ToInt64(await command.ExecuteScalarAsync().ConfigureAwait(false));
                }
            }
        }
    }
}
