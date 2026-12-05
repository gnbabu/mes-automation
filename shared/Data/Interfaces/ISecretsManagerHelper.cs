using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Interfaces
{
    public interface ISecretsManagerHelper
    {
        Task<string> GetSecretJsonAsync(CancellationToken ct = default);
        Task<string?> GetValueAsync(string? keyOverride = null, CancellationToken ct = default);
    }
}
