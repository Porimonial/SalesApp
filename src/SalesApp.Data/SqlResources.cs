using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Linq;

namespace SalesApp.Data
{
    /// <summary>
    /// Загрузка SQL-запросов из встроенных .sql-файлов. Ключ задаётся путём файла
    /// без расширения, например "Reports/BatchStock".
    /// </summary>
    public static class SqlResources
    {
        private const string ResourceSuffix = ".Sql.";
        private static readonly ConcurrentDictionary<string, string> Cache =
            new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        public static string Get(string key, params object[] args)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Ключ SQL-ресурса не задан", nameof(key));
            }

            var resourceKey = key.Replace('\\', '/').Trim('/');
            var sql = Cache.GetOrAdd(resourceKey, Load);
            return args == null || args.Length == 0
                ? sql
                : string.Format(CultureInfo.InvariantCulture, sql, args);
        }

        private static string Load(string key)
        {
            var suffix = ResourceSuffix + key.Replace('/', '.') + ".sql";
            var assembly = typeof(SqlResources).Assembly;
            var resourceName = assembly.GetManifestResourceNames()
                .FirstOrDefault(name => name.EndsWith(suffix, StringComparison.Ordinal));
            if (resourceName == null)
            {
                throw new InvalidOperationException($"SQL-ресурс '{key}' не найден в сборке");
            }

            using (var stream = assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException($"Не удалось прочитать SQL-ресурс '{key}'");
                }
                using (var reader = new StreamReader(stream))
                {
                    return reader.ReadToEnd();
                }
            }
        }
    }
}
