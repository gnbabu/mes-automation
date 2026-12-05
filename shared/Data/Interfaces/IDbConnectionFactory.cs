using System.Data;

namespace Shared.Data.Interfaces
{
    public interface IDbConnectionFactory
    {
        Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken ct);

        Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken ct, string name);

    }
}
