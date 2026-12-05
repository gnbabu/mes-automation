using System;
using System.Collections.Generic;
using System.Text;
using static Shared.Data.Constants.AppConstants;

namespace Shared.Data.Models
{
    public sealed class ProviderRegistrationResponseModel
    {
        public OperationKind Operation { get; set; }
        public string? SITransactionKey { get; set; }
        public string? ModuleTransactionId { get; set; }
        public string? AdditionalModuleTransactionId { get; set; }
        public string? ResponseCode { get; set; }
        public string? ResponseType { get; set; }
        public string? ODSProviderDemographicsId { get; set; } // svcutil marks as string (DataType="integer")
        public string? ResponseMessage { get; set; }
        public string? ResponseDetails { get; set; }
        public string? RawXml { get; set; }
    }
}
