using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Interfaces
{
    public interface IRetryMQFolderProcessor
    {
        Task<(bool Success, Stream? DataStream, long? Length)> ProcessAsync(
                string queueName, string path, Stream content, CancellationToken ct);

    }
}
