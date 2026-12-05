using Shared.Data.Interfaces;
using Shared.Data.Models;
using CON = Shared.Data.Constants;

namespace Shared.Data.Repositories
{
    public sealed class SqlEligibilityRespository : ISqlEligibilityRespository
    {
        private readonly IDbExecutor _db;

        public SqlEligibilityRespository(IDbExecutor db) => _db = db;

        public async Task<int> InsertEligibilityQueue(EligibilityQueueEntry eligbEntry, CancellationToken ct)
        {
            return await _db.QuerySingleOrDefaultProcAsync<int>(
                procName: CON.DbConstants.StoredProcs.InsertEligibilityQueue,
                param: new
                {
                    MESSAGE_ID = eligbEntry.MessageId,
                    STATUS = eligbEntry.status,
                    RABBIT_MQ = eligbEntry.rabbitMQName,
                    REQUEST_PAYLOAD_JSON = eligbEntry.requestPayloadJSON,
                    CreatedBy = eligbEntry.CreatedBy,
                    CreatedOn = eligbEntry.CreatedOn,
                    UpdatedBy = eligbEntry.UpdatedBy,
                    UpdatedOn = eligbEntry.UpdatedOn
                },
                ct: ct);
        }
        public async Task UpdateEligibilityQueue(EligibilityQueueEntry eligbEntry, CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateEligibilityQueue,
                param: new
                {
                    MESSAGE_ID = eligbEntry.MessageId,
                    STATUS = eligbEntry.status,
                    RESPONSE_PAYLOAD_JSON = eligbEntry.responsePayloadJSON,
                    UpdatedBy = eligbEntry.UpdatedBy,
                    UpdatedOn = eligbEntry.UpdatedOn
                },
                ct: ct);
        }
    }
}
