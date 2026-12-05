using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Interfaces
{
    public interface IOnBaseUploader
    {
        Task<int> GetSubmittedFileIdAsync(int docId, byte[] fileBytes, string originalFileName, CancellationToken ct);
        Task<int> GetSubmittedFileIdAsync(int regId, int docId, byte[] fileBytes, string originalFileName, CancellationToken ct);
    }

}
