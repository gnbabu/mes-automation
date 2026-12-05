using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class EndDateJobResult
    {
        public string[] RegistrationId { get; init; } = Array.Empty<string>();
        public int[] ProviderRegistrationLoadId { get; init; } = Array.Empty<int>();
    }
}
