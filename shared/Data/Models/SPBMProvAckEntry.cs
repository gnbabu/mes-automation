using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class SPBMProvAckEntry
    {
        public string siKey { get; init; }
        public string ResponseCode { get; init; }
        public string ResponseType { get; init; }
        public string ResponseMsg { get; init; }
        public string TimeStamp { get; init; }
    }
}
