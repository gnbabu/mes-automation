using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class SmsResult
    {
        public string message { get; set; } = string.Empty;
        public bool success { get; set; }
    }

}
