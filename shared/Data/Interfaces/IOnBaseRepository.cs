using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace Shared.Data.Interfaces
{

    public interface IOnBaseRepository
    {
        // Document / OnBase ID lookups
        Task<int> GetDocumentIdByFileNameAsync(string fileName, CancellationToken ct);
        Task<int> GetOnBaseIdByDocIdAsync(int docId, CancellationToken ct);
        Task SetOnBaseDocumentIdAsync(int documentId, int onBaseDocumentId, CancellationToken ct);

        // Used when building KW-list uploads (regId + docId path)
        Task<DataSet> GetOnBaseDocumentDetailAsync(int regId, int docId, CancellationToken ct);

        // ONBASE_DOCUMENT_PROCESS table helpers
        Task<int> InsertRAMCEDocumentIDAsync(
            string fileName,
            Guid userId,
            CancellationToken ct);

        Task UpdateOnbaseUploadProcessAsync(
            int docID,
            int onBaseID,
            Guid userId,
            CancellationToken ct);

        Task<DataSet> GetOnbaseUploadProcessByFileNameAsync(
            string fileName,
            CancellationToken ct);

        Task DeleteOnbaseUploadProcessByIdAsync(
            int id,
            CancellationToken ct);
    }

}
