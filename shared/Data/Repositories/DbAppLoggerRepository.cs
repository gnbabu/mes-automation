using Microsoft.Extensions.Logging;
using Shared.Data.Interfaces;
using System.ServiceModel.Channels;
using CON = Shared.Data.Constants;

namespace Shared.Data.Repositories
{
    public sealed class DbAppLoggerRepository : IAppDbLogger
    {
        private readonly IDbExecutor _db;

        public DbAppLoggerRepository(IDbExecutor db) => _db = db;

        //System Errors Start
        public Task LogDBAsync(string errType, string errSource, string errMessage, CancellationToken ct = default)
            => _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertErrorLog,
                param: new { Error_Type = errType, Error_Source = errSource, ERROR_MESSAGE = errMessage },
                ct);

        public Task LogDBErrorAsync(string workerName, string? messageId, string message, Exception? exception = null, CancellationToken ct = default)
            => _db.ExecuteProcAsync(
                procName: "dbo.sp_acct_provider_mark_processed",
                param: new { workerName = workerName, messageId = messageId, message = message, exception = exception },
                ct);

        public Task LogDBInfoAsync(string workerName, string? messageId, string message, CancellationToken ct = default) 
            => _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.Insert,
                param: new { worker_name = workerName, message_id = messageId, message = message },
                ct);

        public Task LogDBWarningAsync(string workerName, string? messageId, string message, CancellationToken ct = default)
            => _db.ExecuteProcAsync(
                procName: "dbo.sp_acct_provider_mark_processed",
                param: new { workerName = workerName, messageId = messageId, message = message },
                ct);
        //System Errors End

        //MQ System Errors Start
        public Task LogMQWorkerDBAsync(Guid threadId, string msgErr, string priority, Guid createdBy, CancellationToken ct = default
            , [System.Runtime.CompilerServices.CallerMemberName] string? caller = null
        )
            => _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertMQ_WorkerLog,
                param: new
                {
                    ThreadId = threadId,
                    Message = msgErr,
                    ProcessName = caller,
                    MachineName = Environment.MachineName,
                    Priority = priority,
                    CreatedBy = createdBy,
                    CreatedOn = DateTime.Now
                },
                ct);

        public Task LogMQWorkerDBErrorAsync(Guid threadId, string msgErr, Guid createdBy, CancellationToken ct = default
            , [System.Runtime.CompilerServices.CallerMemberName] string? caller = null
        )
            => _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertMQ_WorkerLog,
                param: new
                {
                    ThreadId = threadId,
                    Message = msgErr,
                    ProcessName = caller,
                    MachineName = Environment.MachineName,
                    Priority = CON.DbConstants.ErrorType.Error,
                    CreatedBy = createdBy,
                    CreatedOn = DateTime.Now
                },
                ct);

        public Task LogMQWorkerDBInfoAsync(Guid threadId, string msgErr, Guid createdBy, CancellationToken ct = default
            , [System.Runtime.CompilerServices.CallerMemberName] string? caller = null
        )
            => _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertMQ_WorkerLog,
                param: new
                {
                    ThreadId = threadId,
                    Message = msgErr,
                    ProcessName = caller,
                    MachineName = Environment.MachineName,
                    Priority = CON.DbConstants.ErrorType.Information,
                    CreatedBy = createdBy,
                    CreatedOn = DateTime.Now
                },
                ct);

        public Task LogMQWorkerDBWarningAsync(Guid threadId, string msgErr, Guid createdBy, CancellationToken ct = default
            ,[System.Runtime.CompilerServices.CallerMemberName] string? caller = null
        )
            => _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertMQ_WorkerLog,
                param: new { 
                    ThreadId = threadId, 
                    Message = msgErr, 
                    ProcessName = caller,
                    MachineName = Environment.MachineName,
                    Priority = CON.DbConstants.ErrorType.Warning,
                    CreatedBy = createdBy,
                    CreatedOn = DateTime.Now
                },
                ct);
        //MQ System Errors End

        //RA MCE System Errors Start
        public Task LogRAMCEWorkerDBAsync(Guid threadId, string msgErr, int priority, Guid createdBy, CancellationToken ct = default
            , [System.Runtime.CompilerServices.CallerMemberName] string? caller = null
        )
            => _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertLogRemittanceAdviceMCE,
                param: new
                {
                    ThreadId = threadId,
                    Message = msgErr,
                    ProcessName = caller,
                    Machine = Environment.MachineName,
                    Priority = priority,
                    User = createdBy
                },
                ct);

        public Task LogRAMCEWorkerDBErrorAsync(Guid threadId, string msgErr, Guid createdBy, CancellationToken ct = default
            , [System.Runtime.CompilerServices.CallerMemberName] string? caller = null
        )
            => _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertLogRemittanceAdviceMCE,
                param: new
                {
                    ThreadId = threadId,
                    Message = msgErr,
                    ProcessName = caller,
                    Machine = Environment.MachineName,
                    Priority = CON.DbConstants.ErrorTypeId.Error,
                    User = createdBy
                },
                ct);

        public Task LogRAMCEWorkerDBInfoAsync(Guid threadId, string msgErr, Guid createdBy, CancellationToken ct = default
            , [System.Runtime.CompilerServices.CallerMemberName] string? caller = null
        )
            => _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertLogRemittanceAdviceMCE,
                param: new
                {
                    ThreadId = threadId,
                    Message = msgErr,
                    ProcessName = caller,
                    Machine = Environment.MachineName,
                    Priority = CON.DbConstants.ErrorTypeId.Information,
                    User = createdBy
                },
                ct);

        public Task LogRAMCEWorkerDBWarningAsync(Guid threadId, string msgErr, Guid createdBy, CancellationToken ct = default
            , [System.Runtime.CompilerServices.CallerMemberName] string? caller = null
        )
            => _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertLogRemittanceAdviceMCE,
                param: new
                {
                    ThreadId = threadId,
                    Message = msgErr,
                    ProcessName = caller,
                    Machine = Environment.MachineName,
                    Priority = CON.DbConstants.ErrorTypeId.Warning,
                    User = createdBy
                },
                ct);
        //RA MCE System Errors End

    }
}
