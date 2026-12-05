using Shared.Data.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Interfaces
{
    public interface IOnBaseClient
    {
        Task<OnBaseResponse> UploadXmlAsync(string fileName, string xmlPayload, CancellationToken ct);
    }

}
