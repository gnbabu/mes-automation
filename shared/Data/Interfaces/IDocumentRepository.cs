using Shared.Data.Models;

namespace Shared.Data.Interfaces
{
    public interface IDocumentRepository
    {
        Task<int> InsertAsync(
            CreateDocumentRequest request,
            CancellationToken ct = default);

        Task<DocumentRecord?> GetByIdAsync(
            int documentId,
            CancellationToken ct = default);

        Task UpdateStoragePathAsync(
            int documentId,
            string storagePath,
            string? versionId,
            Guid updatedBy,
            CancellationToken ct = default);

        Task UpdateUploadStatusAsync(
            int documentId,
            int uploadStatusId,
            Guid updatedBy,
            CancellationToken ct = default);
    }
}