using System;
using System.Collections.Generic;
using System.Text;
using static Shared.Data.Constants.AppConstants;

namespace Shared.Data.Models
{
    public sealed class OnBaseResponse
    {
        public string RequestID { get; init; } = string.Empty;
        public string Result { get; init; } = string.Empty;
        public string ErrorMessage { get; init; } = string.Empty;
        public string OnBaseDocumentID { get; init; } = string.Empty;

        public bool IsSuccess => string.Equals(Result, OnBaseConstants.Success, StringComparison.OrdinalIgnoreCase);
    }

}
