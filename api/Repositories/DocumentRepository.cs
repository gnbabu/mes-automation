using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;
using Microsoft.Data.SqlClient;
using Shared.Data.Models;

namespace AutomationAPI.Repositories
{
    public class DocumentRepository : IDocumentRepository
    {
        private readonly SqlDataAccessHelper _db;

        public DocumentRepository(
            SqlDataAccessHelper db)
        {
            _db = db;
        }

        public async Task<DocumentRecord?> GetByIdAsync(
            int documentId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@DocumentId",
                    documentId)
            };

            var documents =
                await _db.ExecuteReaderAsync(
                    SqlDbConstants.DocumentGetById,
                    parameters,
                    reader => new DocumentRecord
                    {
                        DocumentId =
                            reader.GetInt32(
                                reader.GetOrdinal("DocumentId")),

                        DocumentTypeId =
                            reader.GetInt32(
                                reader.GetOrdinal("DocumentTypeId")),

                        OriginalFileName =
                            reader.GetString(
                                reader.GetOrdinal("OriginalFileName")),

                        StorageProvider =
                            reader.GetString(
                                reader.GetOrdinal("StorageProvider")),

                        BucketName =
                            reader.IsDBNull(
                                reader.GetOrdinal("BucketName"))
                                    ? string.Empty
                                    : reader.GetString(
                                        reader.GetOrdinal("BucketName")),

                        StoragePath =
                            reader.GetString(
                                reader.GetOrdinal("StoragePath")),

                        VersionId =
                            reader.IsDBNull(
                                reader.GetOrdinal("VersionId"))
                                    ? null
                                    : reader.GetString(
                                        reader.GetOrdinal("VersionId")),

                        ContentTypeId =
                            reader.GetInt32(
                                reader.GetOrdinal("ContentTypeId"))
                    });

            return documents.FirstOrDefault();
        }

        public async Task<int> InsertAsync(
            Models.CreateDocumentRequest request)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@DocumentTypeId",
                    request.DocumentTypeId),

                new SqlParameter(
                    "@OriginalFileName",
                    request.OriginalFileName),

                new SqlParameter(
                    "@ContentTypeId",
                    request.ContentTypeId),

                new SqlParameter(
                    "@FileExtension",
                    (object?)request.FileExtension ?? DBNull.Value),

                new SqlParameter(
                    "@FileSizeBytes",
                    request.FileSizeBytes),

                new SqlParameter(
                    "@StorageProvider",
                    request.StorageProvider),

                new SqlParameter(
                    "@BucketName",
                    request.BucketName),

                new SqlParameter(
                    "@StoragePath",
                    request.StoragePath),

                new SqlParameter(
                    "@VersionId",
                    (object?)request.VersionId ?? DBNull.Value),

                new SqlParameter(
                    "@Sha256Hash",
                    (object?)request.Sha256Hash ?? DBNull.Value),

                new SqlParameter(
                    "@UploadStatusId",
                    request.UploadStatusId),

                new SqlParameter(
                    "@CreatedBy",
                    (object?)request.CreatedBy ?? DBNull.Value)
            };

            return await _db.ExecuteScalarAsync<int>(
                SqlDbConstants.DocumentInsert,
                parameters);
        }
    }
}