using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class NotificationModels
    {
        public sealed record GetRegIDs(int regID);

        public sealed record EmailRecipient( string EmailAddress);

        public sealed record EftErrorContext(
            string RegId,
            string ReturnCodeDescription,
            ProviderContactInfo Provider);

    }
}
