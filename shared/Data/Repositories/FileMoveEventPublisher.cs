using Microsoft.Extensions.Logging;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Repositories
{
    public sealed class FileMoveEventPublisher : IFileMoveEventPublisher
    {
        private readonly ILogger<FileMoveEventPublisher> _logger;

        public FileMoveEventPublisher(ILogger<FileMoveEventPublisher> logger)
        {
            _logger = logger;
        }

        public Task PublishFileMovedAsync(FileMovedEvent fileMovedEvent, CancellationToken cancellationToken)
        {
            // Intentionally no-op. This is where you'll publish to RabbitMQ later.
            _logger.LogInformation("Placeholder publish for moved file {FileName}", fileMovedEvent.FileName);
            return Task.CompletedTask;
        }
    }
}
