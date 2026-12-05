using Shared.Data.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Interfaces
{
    public interface IFileMoveEventPublisher
    {
        Task PublishFileMovedAsync(FileMovedEvent fileMovedEvent, CancellationToken cancellationToken);
    }

}
