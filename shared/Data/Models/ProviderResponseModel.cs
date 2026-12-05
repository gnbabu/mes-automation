using static Shared.Data.Constants.AppConstants;

namespace Shared.Data.Models
{
    public sealed class ProviderResponseModel
    {
        public OperationKind Operation { get; init; }
        public string? SITransactionKey { get; init; }
        public string? ModuleTransactionId { get; init; }
        public string? AdditionalModuleTransactionId { get; init; }
        public string? ResponseCode { get; init; }
        public string? ResponseType { get; init; }
        public string? ODSProviderDemographicsId { get; init; }
        public string? ResponseMessage { get; init; }
        public string? ResponseDetails { get; init; }
        public string RawXml { get; init; } = string.Empty;
    }
}
