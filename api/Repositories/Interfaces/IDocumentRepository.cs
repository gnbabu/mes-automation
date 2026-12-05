using AutomationAPI.Repositories.Models;
using Shared.Data.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface IDocumentRepository
    {
        Task<int> InsertAsync(
            Models.CreateDocumentRequest request);

        Task<DocumentRecord?> GetByIdAsync(
            int documentId);
    }
}
