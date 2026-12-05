using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Interfaces
{
    public interface IBMMqClient : IAsyncDisposable
    {
        Task ConnectAsync(string mqUser, string mqPass, CancellationToken ct);
        Task<IReadOnlyList<string>> DrainQueueAsync(
            string queueName,
            string mqUser,
            string mqPass,
            CancellationToken ct);


    }
}
