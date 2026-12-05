using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using SalesApp.Data;

namespace SalesApp.Api.Services
{
    /// <summary>
    /// Универсальный сервис, который по JSON из формы определяет таблицу и операцию
    /// и сам составляет параметризованный SQL INSERT / UPDATE / DELETE.
    /// </summary>
    public class MutationService
    {
        private readonly IDbProvider _db;

        public MutationService(IDbProvider db)
        {
            _db = db;
        }

        public async Task<IReadOnlyList<Dictionary<string, object>>> GetRowsAsync(string tableName)
        {
            var table = RequireTable(tableName);
            return await _db.QueryAsync(SqlResources.Get("Mutation/Select", table.Name, table.PrimaryKey));
        }

        public async Task<MutationResult> ApplyAsync(MutationRequest request)
        {
            if (request == null) throw new ApiException(400, "Пустой запрос");
            var table = RequireTable(request.TableName);
            var operation = (string.IsNullOrWhiteSpace(request.Operation) ? "insert" : request.Operation).Trim().ToLowerInvariant();

            switch (operation)
            {
                case "insert":
                    return await InsertAsync(table, request.Values ?? new Dictionary<string, JsonElement>());
                case "update":
                    return await UpdateAsync(table, request);
                case "delete":
                    return await DeleteAsync(table, request);
                default:
                    throw new ApiException(400, "Неизвестная операция. Допустимо: insert, update, delete");
            }
        }

        private static DbSchema.Table RequireTable(string tableName)
        {
            var table = DbSchema.GetTable(tableName);
            if (table == null)
            {
                throw new ApiException(400, $"Таблица '{tableName}' не описана в схеме БД");
            }
            return table;
        }

        private async Task<MutationResult> InsertAsync(DbSchema.Table table, Dictionary<string, JsonElement> rawValues)
        {
            var values = NormalizeValues(table, rawValues, false);
            if (values.Count == 0) throw new ApiException(400, "Не передано ни одного поля для вставки");

            var columns = values.Keys.ToList();
            var parameters = values.Values.ToArray();
            var sql = SqlResources.Get("Mutation/Insert", table.Name,
                string.Join(", ", columns),
                string.Join(", ", columns.Select((_, i) => "@p" + i)));

            var id = await _db.InsertAsync(sql, parameters);
            return new MutationResult
            {
                TableName = table.Name,
                Operation = "insert",
                InsertedId = id,
                RowsAffected = 1,
                Sql = sql
            };
        }

        private async Task<MutationResult> UpdateAsync(DbSchema.Table table, MutationRequest request)
        {
            var allValues = NormalizeValues(table, request.Values ?? new Dictionary<string, JsonElement>(), false);
            var idValue = allValues.TryGetValue(table.PrimaryKey, out var id) ? id : null;
            var setValues = allValues.Where(kv => kv.Key != table.PrimaryKey)
                .ToDictionary(kv => kv.Key, kv => kv.Value);

            if (setValues.Count == 0) throw new ApiException(400, "Не передано полей для обновления");

            var whereValues = NormalizeValues(table, request.Where ?? new Dictionary<string, JsonElement>(), false);
            if (whereValues.Count == 0 && idValue != null)
            {
                whereValues[table.PrimaryKey] = idValue;
            }
            if (whereValues.Count == 0) throw new ApiException(400, "Для UPDATE укажите Id или условие where");

            var parameters = new List<object>();
            var setParts = setValues.Select(kv =>
            {
                parameters.Add(kv.Value);
                return $"{kv.Key} = @p{parameters.Count - 1}";
            });
            var setClause = string.Join(", ", setParts);
            var whereParts = BuildWhere(whereValues, parameters);

            var sql = SqlResources.Get("Mutation/Update", table.Name,
                setClause, string.Join(" AND ", whereParts));
            var affected = await _db.ExecuteAsync(sql, parameters.ToArray());
            return new MutationResult
            {
                TableName = table.Name,
                Operation = "update",
                RowsAffected = affected,
                Sql = sql
            };
        }

        private async Task<MutationResult> DeleteAsync(DbSchema.Table table, MutationRequest request)
        {
            var whereValues = NormalizeValues(table, request.Where ?? new Dictionary<string, JsonElement>(), false);
            if (whereValues.Count == 0)
            {
                var values = NormalizeValues(table, request.Values ?? new Dictionary<string, JsonElement>(), false);
                if (values.TryGetValue(table.PrimaryKey, out var id)) whereValues[table.PrimaryKey] = id;
            }
            if (whereValues.Count == 0) throw new ApiException(400, "Для DELETE укажите Id или условие where");

            var parameters = new List<object>();
            var whereParts = BuildWhere(whereValues, parameters);
            var sql = SqlResources.Get("Mutation/Delete", table.Name, string.Join(" AND ", whereParts));
            var affected = await _db.ExecuteAsync(sql, parameters.ToArray());
            return new MutationResult
            {
                TableName = table.Name,
                Operation = "delete",
                RowsAffected = affected,
                Sql = sql
            };
        }

        private static List<string> BuildWhere(Dictionary<string, object> whereValues, List<object> parameters)
        {
            var parts = new List<string>();
            foreach (var kv in whereValues)
            {
                if (kv.Value == null)
                {
                    parts.Add(SqlResources.Get("Mutation/WhereIsNull", kv.Key));
                }
                else
                {
                    parameters.Add(kv.Value);
                    parts.Add(SqlResources.Get("Mutation/WhereEquals", kv.Key, parameters.Count - 1));
                }
            }
            return parts;
        }

        private static Dictionary<string, object> NormalizeValues(
            DbSchema.Table table, Dictionary<string, JsonElement> raw, bool ignoreMissingRequired)
        {
            var result = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (var pair in raw)
            {
                var columnName = DbSchema.CanonicalColumn(table.Name, pair.Key);
                if (!DbSchema.HasColumn(table.Name, columnName))
                {
                    throw new ApiException(400, $"Поле '{pair.Key}' не существует в таблице {table.Name}");
                }
                if (columnName == table.PrimaryKey && pair.Value.ValueKind == JsonValueKind.Null) continue;

                var column = table.Columns.FirstOrDefault(c => c.Name == columnName);
                var value = ConvertValue(pair.Value, column, table.Name, columnName, ignoreMissingRequired);
                result[columnName] = value;
            }
            return result;
        }

        private static object ConvertValue(
            JsonElement element, DbSchema.Column column, string tableName, string columnName, bool ignoreMissingRequired)
        {
            if (element.ValueKind == JsonValueKind.Null || element.ValueKind == JsonValueKind.Undefined)
            {
                if (column?.Required == true && !ignoreMissingRequired)
                {
                    throw new ApiException(400, $"Обязательное поле '{columnName}' таблицы {tableName} пустое");
                }
                return null;
            }

            var type = column?.Type ?? "TEXT";
            switch (element.ValueKind)
            {
                case JsonValueKind.String:
                    var text = element.GetString() ?? string.Empty;
                    if (type == "INTEGER")
                    {
                        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)) return number;
                        throw new ApiException(400, $"Поле '{columnName}' должно быть целым числом");
                    }
                    if (type == "REAL")
                    {
                        if (double.TryParse(text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var real)) return real;
                        throw new ApiException(400, $"Поле '{columnName}' должно быть числом");
                    }
                    if (columnName.EndsWith("Date", StringComparison.OrdinalIgnoreCase) && text.Length >= 10)
                    {
                        return text.Substring(0, 10);
                    }
                    if (column?.Required == true && string.IsNullOrWhiteSpace(text))
                    {
                        throw new ApiException(400, $"Обязательное поле '{columnName}' пустое");
                    }
                    return text;

                case JsonValueKind.Number:
                    if (type == "INTEGER") return element.GetInt64();
                    if (type == "REAL") return element.GetDouble();
                    return element.GetRawText();

                case JsonValueKind.True:
                case JsonValueKind.False:
                    return type == "TEXT" ? (element.GetBoolean() ? "1" : "0") : (object)(element.GetBoolean() ? 1 : 0);

                default:
                    throw new ApiException(400, $"Неподдерживаемое значение поля '{columnName}'");
            }
        }
    }
}
