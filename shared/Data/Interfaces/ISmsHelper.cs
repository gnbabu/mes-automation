using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Interfaces
{
    public interface ISmsHelper
    {
        Task TrySendProviderSmsAsync(
            string regId,
            string message,
            CancellationToken ct);
    }
}
