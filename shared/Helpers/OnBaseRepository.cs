using Shared.Data.Interfaces;
using System.Data;
using CON = Shared.Data.Constants; // placeholder constants namespace alias

namespace Shared.Helpers
{
    public sealed class OnBaseRepository : IOnBaseRepository
    {
        private readonly IDbExecutor _db;

        public OnBaseRepository(IDbExecutor db) => _db = db;

        // ---------------------------------------------------------------------
        // Document / OnBase ID lookups
        // ---------------------------------------------------------------------

        public async Task<int> GetDocumentIdByFileNameAsync(string fileName, CancellationToken ct)
        {
            int? maybeId = await _db.QuerySingleOrDefaultProcAsync<int?>(
                procName: CON.DbConstants.StoredProcs.GetDocumentIDByFileName, // <-- placeholder
                param: new { DOCUMENT_NAME = fileName },
                ct: ct);

            // Return 0 if the proc returns NULL or no row
            return maybeId ?? 0;
        }

        public async Task<int> GetOnBaseIdByDocIdAsync(int docId, CancellationToken ct)
        {
            // EXEC [usp_GetOnbaseIDByDocId]
            int? maybeId = await _db.QuerySingleOrDefaultProcAsync<int?>(
                procName: CON.DbConstants.StoredProcs.GetOnbaseIDByDocId, // <-- placeholder
                param: new
                {
                    DOCUMENT_ID = docId
                },
                ct: ct);

            // Return 0 if the proc returns NULL or no row
            return maybeId ?? 0;
        }

        public async Task SetOnBaseDocumentIdAsync(int documentId, int onBaseDocumentId, CancellationToken ct)
        {
            // EXEC [usp_SetOnBaseDocumentID]
            await _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.SetOnBaseDocumentID, // <-- placeholder
                param: new
                {
                    DOCUMENT_ID = documentId,
                    ONBASE_DOCUMENT_ID = onBaseDocumentId
                },
                ct: ct);
        }

        public async Task<DataSet> GetOnBaseDocumentDetailAsync(int regId, int docId, CancellationToken ct)
        {
            // EXEC [usp_GetOnBaseDocumentDetail]
            return await _db.QueryDataSetProcAsync(
                procName: CON.DbConstants.StoredProcs.GetOnBaseDocumentDetail, // <-- placeholder
                param: new
                {
                    REG_ID = regId,
                    DOCUMENT_ID = docId
                },
                ct: ct);
        }

        // ---------------------------------------------------------------------
        // ONBASE_DOCUMENT_PROCESS table helpers
        // ---------------------------------------------------------------------

        public async Task<int> InsertRAMCEDocumentIDAsync(string fileName, Guid userId, CancellationToken ct)
        {
            // EXEC [usp_INSERT_ONBASE_DOCUMENT_PROCESS]
            return await _db.QuerySingleOrDefaultProcAsync<int>(
                procName: CON.DbConstants.StoredProcs.InsertRAMCEDocumentID, // <-- placeholder
                param: new
                {
                    FILE_NAME = fileName,
                    LAST_MODIFIED_USER = userId,
                    LAST_MODIFIED_DATE_TIME = DateTime.Now
                },
                ct: ct);
        }

        public async Task UpdateOnbaseUploadProcessAsync(int docID, int onBaseID, Guid userId, CancellationToken ct)
        {
            // EXEC [USP_UPDATE_ONBASE_DOCUMENT_PROCESS]
            await _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateOnbaseDocumentProcess, // <-- placeholder
                param: new
                {
                    DOCUMENT_ID = docID,
                    ONBASE_DOCUMENT_ID = onBaseID,
                    LAST_MODIFIED_USER = userId,
                    LAST_MODIFIED_DATE_TIME = DateTime.Now
                },
                ct: ct);
        }

        public async Task<DataSet> GetOnbaseUploadProcessByFileNameAsync(string fileName, CancellationToken ct)
        {
            // EXEC [usp_SELECT_ONBASE_DOCUMENT_PROCESS_BY_FILENAME]
            return await _db.QueryDataSetProcAsync(
                procName: CON.DbConstants.StoredProcs.SelectOnbaseDocumentProcessByFileName, // <-- placeholder
                param: new
                {
                    FILE_NAME = fileName
                },
                ct: ct);
        }

        public async Task DeleteOnbaseUploadProcessByIdAsync(int id, CancellationToken ct)
        {
            // EXEC [USP_DELETE_ONBASE_DOCUMENT_PROCESS_BY_ID]
            await _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.DeleteOnbaseDocumentProcessById, // <-- placeholder
                param: new
                {
                    ID = id
                },
                ct: ct);
        }
    }
}