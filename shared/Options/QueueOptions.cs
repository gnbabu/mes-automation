using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Options
{
    public sealed class QueueOptions
    {
        public string PCWPartner { get; init; } = string.Empty;
        public string MitsAck { get; init; } = string.Empty;
        public string ProviderReply { get; init; } = string.Empty;
        public string PSMPartner { get; init; } = string.Empty;
        public string FIAck { get; init; } = string.Empty;
        public string SPBMAck { get; init; } = string.Empty;
        public string PSMPortalAck { get; init; } = string.Empty;
        public string PCWPortalAck { get; init; } = string.Empty;
        public string EVVAck { get; init; } = string.Empty;
        public string ProviderRegReply { get; init; } = string.Empty;
    }

}
