using Shared.Data.Interfaces;
using Shared.Data.Models;
using CON = Shared.Data.Constants;

namespace Shared.Data.Repositories
{
    public sealed class SqlDocumentRepository
        : IDocumentRepository
    {
        private readonly IDbExecutor _db;

        public SqlDocumentRepository(
            IDbExecutor db)
        {
            _db = db;
        }

        public async Task<int> InsertAsync(
            CreateDocumentRequest request,
            CancellationToken ct = default)
        {
            return await _db
                .QuerySingleOrDefaultProcAsync<int>(
                    procName:
                        CON.DbConstants.StoredProcs
                            .InsertDocument,
                    param: new
                    {
                        request.DocumentTypeId,
                        request.OriginalFileName,
                        request.ContentTypeId,
                        request.FileExtension,
                        request.FileSizeBytes,
                        request.StorageProvider,
                        request.BucketName,
                        request.StoragePath,
                        request.VersionId,
                        request.Sha256Hash,
                        request.UploadStatusId,
                        request.CreatedBy
                    },
                    ct: ct);
        }

        public async Task<DocumentRecord?> GetByIdAsync(
            int documentId,
            CancellationToken ct = default)
        {
            return await _db
                .QuerySingleOrDefaultProcAsync<DocumentRecord>(
                    procName:
                        CON.DbConstants.StoredProcs
                            .GetDocumentById,
                    param: new
                    {
                        DocumentId = documentId
                    },
                    ct: ct);
        }

        public async Task UpdateStoragePathAsync(
            int documentId,
            string storagePath,
            string? versionId,
            Guid updatedBy,
            CancellationToken ct = default)
        {
            await _db.ExecuteProcAsync(
                procName:
                    CON.DbConstants.StoredProcs
                        .UpdateDocumentStoragePath,
                param: new
                {
                    DocumentId = documentId,
                    StoragePath = storagePath,
                    VersionId = versionId,
                    UpdatedBy = updatedBy
                },
                ct: ct);
        }

        public async Task UpdateUploadStatusAsync(
            int documentId,
            int uploadStatusId,
            Guid updatedBy,
            CancellationToken ct = default)
        {
            await _db.ExecuteProcAsync(
                procName:
                    CON.DbConstants.StoredProcs
                        .UpdateDocumentUploadStatus,
                param: new
                {
                    DocumentId = documentId,
                    UploadStatusId = uploadStatusId,
                    UpdatedBy = updatedBy
                },
                ct: ct);
        }
    }
}