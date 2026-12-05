using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class SmsServiceResult
    {
        public long sms_id { get; set; }
        public string status_code { get; set; } = string.Empty;
        public string request_id { get; set; } = string.Empty;

        public override string ToString()
        {
            return $"sms_id: {sms_id}, status_code: {status_code}, request_id: {request_id}";
        }
    }
}
