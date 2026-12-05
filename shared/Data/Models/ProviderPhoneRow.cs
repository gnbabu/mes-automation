using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class ProviderPhoneRow
    {
        public string? PHONE1 { get; init; }
        public bool CAN_TEXT1 { get; init; }

        public string? PHONE2 { get; init; }
        public bool CAN_TEXT2 { get; init; }
    }

}
