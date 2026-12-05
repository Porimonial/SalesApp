using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SalesApp.Data
{
    /// <summary>
    /// Абстракция соединения с базой данных. Сервис работает только с этим интерфейсом
    /// и не зависит от конкретного провайдера (SQLite, SQL Server и т.д.).
    /// </summary>
    public interface IDbSession
    {
        Task<IReadOnlyList<Dictionary<string, object>>> QueryAsync(string sql, params object[] parameters);
        Task<object> ScalarAsync(string sql, params object[] parameters);
        Task<int> ExecuteAsync(string sql, params object[] parameters);
        Task<long> InsertAsync(string sql, params object[] parameters);
    }

    /// <summary>
    /// Провайдер базы данных: создаёт соединения и управляет транзакциями.
    /// </summary>
    public interface IDbProvider : IDbSession
    {
        Task InitializeAsync();
        Task<T> InTransactionAsync<T>(Func<IDbSession, Task<T>> work);
    }
}
