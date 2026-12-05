using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Interfaces
{
    public interface IAppDbLogger
    {
        //System Errors Start
        Task LogDBAsync(string errType, string errSource, string errMessage, CancellationToken ct = default);
        Task LogDBInfoAsync(string workerName, string? messageId, string message, CancellationToken ct = default);
        Task LogDBWarningAsync(string workerName, string? messageId, string message, CancellationToken ct = default);
        Task LogDBErrorAsync(string workerName, string? messageId, string message, Exception? exception = null, CancellationToken ct = default);
        //System Errors End

        //MQ System Errors Start
        Task LogMQWorkerDBAsync(Guid threadId, string msgErr, string priority, Guid createdBy, CancellationToken ct = default, [System.Runtime.CompilerServices.CallerMemberName] string? caller = null);
        Task LogMQWorkerDBInfoAsync(Guid threadId, string msgErr, Guid createdBy, CancellationToken ct = default, [System.Runtime.CompilerServices.CallerMemberName] string? caller = null);
        Task LogMQWorkerDBWarningAsync(Guid threadId, string msgErr, Guid createdBy, CancellationToken ct = default, [System.Runtime.CompilerServices.CallerMemberName] string? caller = null);
        Task LogMQWorkerDBErrorAsync(Guid threadId, string msgErr, Guid createdBy, CancellationToken ct = default, [System.Runtime.CompilerServices.CallerMemberName] string? caller = null);
        //MQ System Errors End

        //RA MCE System Errors Start
        Task LogRAMCEWorkerDBAsync(Guid threadId, string msgErr, int priority, Guid createdBy, CancellationToken ct = default, [System.Runtime.CompilerServices.CallerMemberName] string? caller = null);
        Task LogRAMCEWorkerDBInfoAsync(Guid threadId, string msgErr, Guid createdBy, CancellationToken ct = default, [System.Runtime.CompilerServices.CallerMemberName] string? caller = null);
        Task LogRAMCEWorkerDBWarningAsync(Guid threadId, string msgErr, Guid createdBy, CancellationToken ct = default, [System.Runtime.CompilerServices.CallerMemberName] string? caller = null);
        Task LogRAMCEWorkerDBErrorAsync(Guid threadId, string msgErr, Guid createdBy, CancellationToken ct = default, [System.Runtime.CompilerServices.CallerMemberName] string? caller = null);
        //RA MCE System Errors End

    }
}
