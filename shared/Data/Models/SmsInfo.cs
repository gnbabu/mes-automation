using Shared.Helpers;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class SmsInfo
    {
        private string? _message;

        public string mobile_number { get; set; } = string.Empty;

        public string message
        {
            get => _message ?? string.Empty;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    _message = string.Empty;
                    return;
                }

                // Legacy behavior: strip HTML and limit to 160 chars
                var stripped = TextSanitizer.StripHtml(value);

                _message = stripped.Length > 160
                    ? stripped.Substring(0, 160)
                    : stripped;
            }
        }
    }

}
