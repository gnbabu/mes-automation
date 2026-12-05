using Microsoft.Extensions.Logging;
using Shared.Data.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Repositories
{
    public sealed class RetryMQFolderRepository : IRetryMQFolderProcessor
    {
        private readonly ILogger<RetryMQFolderRepository> _logger;

        public RetryMQFolderRepository(ILogger<RetryMQFolderRepository> logger) => _logger = logger;

        public async Task<(bool Success, Stream? DataStream, long? Length)> ProcessAsync(
            string queueName, string path, Stream content, CancellationToken ct)
        {
            try
            {
                // If incoming 'content' is already seekable and owned by caller, you can just return it.
                // Otherwise, copy to a new MemoryStream to ensure the caller can re-read.
                MemoryStream buffer = new();
                await content.CopyToAsync(buffer, ct).ConfigureAwait(false);
                buffer.Position = 0; // reset for caller

                _logger.LogInformation(
                    "Read stream payload from {Path} for {Queue}. Size={Bytes}",
                    path, queueName, buffer.Length);

                return (true, buffer, buffer.Length);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Stream read failed for {Path} (Queue={Queue})", path, queueName);
                return (false, null, null);
            }
        }


    }
}
