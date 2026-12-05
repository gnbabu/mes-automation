using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Options
{
    public sealed class SmsOptions
    {
        public bool TestSmsEnabled { get; init; } = false;
        public string TestSmsMobileNumber { get; init; } = string.Empty;

        public string ApiKey { get; init; } = string.Empty;
        public string EndpointUrl { get; init; } =
            "http://api.maximus.messagingchannel.com/rest/v1/OHPROVIDER/sms";

        public string DefaultMessage { get; init; } =
            "You have a new message from OHIO Medicaid. Please login to your account to view it.";
    }

}
