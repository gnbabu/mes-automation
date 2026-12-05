using Shared.Data.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Interfaces
{
    public interface ISIMQRepository
    {
        Task<IReadOnlyList<ProviderStagingRow>> FetchPendingAsync(int batchSize, CancellationToken ct);

        Task MarkProcessedAsync(long id, CancellationToken ct);

        Task MarkErrorAsync(long id, string error, CancellationToken ct);

        Task InsertMQ_MESSAGE(MQMessageEntry mqEntry, CancellationToken ct);

        Task UpdateMQ_MESSAGE(MQMessageEntry mqEntry, CancellationToken ct);

        Task UpdateTransactionQueueEVVProvAck(
            EVVProvAckEntry entry,
            Guid updatedBy,
            CancellationToken ct);

        Task UpdateTransactionQueueFIProvAckEntry(
            FIProvAckEntry entry,
            Guid updatedBy,
            CancellationToken ct);
        Task InsertUpdateEFTTransactionQueueFIProvAckEntry(
    FIProvAckEntry entry,string Medicaid_ID,
    Guid updatedBy,
    CancellationToken ct);

        Task UpdateTransactionQueueMITSProvAckEntry(
            MITSProvAckEntry entry,
            Guid updatedBy,
            CancellationToken ct);

        Task UpdateTransactionQueuePCWProvAckEntry(
            PCWProvAckEntry entry,
            Guid updatedBy,
            CancellationToken ct);

        Task UpdateTransactionQueuePSMProvAckEntry(
            PSMProvAckEntry entry,
            Guid updatedBy,
            CancellationToken ct);

        Task UpdateTransactionQueueSIProvEntry(
            SIProvEntry entry,
            Guid updatedBy,
            CancellationToken ct);

        Task UpdateProvRegSIOutboundEntry(
            SIProvRegEntry entry,
            Guid updatedBy,
            CancellationToken ct);

        Task UpdateProvRegFIOutboundEntry(
            FIProvAckEntry entry,
            Guid updatedBy,
            CancellationToken ct);

        Task UpdateProvRegSPBMOutboundEntry(
            SPBMProvAckEntry entry,
            Guid updatedBy,
            CancellationToken ct);

        Task UpdateTransactionQueueSPBMProvAckEntryk(
            SPBMProvAckEntry entry,
            Guid updatedBy,
            CancellationToken ct);

        Task InsertRAMCE_MESSAGE(RAMCEMessageEntry mqEntry, CancellationToken ct);

        Task UpdateRAMCE_MESSAGE(RAMCEMessageEntry mqEntry, CancellationToken ct);

        Task UpdateRAMCE_MESSAGEStatus(RAMCEMessageEntry mqEntry, CancellationToken ct);

        Task<string> GetRecipientsAsync(int sendToTypeID, int regId, CancellationToken ct);

        Task<int> GetRegIdByMedicaidIdAsync(string medID, CancellationToken ct);

        Task<ProviderContactInfo?> GetProviderContactInfoAsync(string regId, CancellationToken ct);

        /// <summary>
        /// Persists a communication event after a notification is sent.
        /// Mirrors legacy CreateCommunicationEvent behavior.
        /// </summary>
        Task CreateCommunicationEventAsync(string regId, string templateName, IReadOnlyDictionary<string, object> fields, CancellationToken ct);
        Task InsertSmsAuditAsync(
            string regId,
            string phone,
            string body,
            string subject,
            string result,
            CancellationToken ct);
        Task<IReadOnlyList<ProviderPhone>> GetProviderPhonesAsync(
            string regId,
            CancellationToken ct);
    }
}
