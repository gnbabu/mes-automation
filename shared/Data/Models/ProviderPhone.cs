using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class ProviderPhone
    {
        public string Number { get; init; } = string.Empty;
        public bool CanText { get; init; }
    }

}
