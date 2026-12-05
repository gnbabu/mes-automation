using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class EligibilityQueueEntry
    {
        public Guid MessageId { get; init; }
        public string status { get; init; }
        public string rabbitMQName { get; init; }
        public string requestPayloadJSON { get; init; }
        public string responsePayloadJSON { get; init; }
        public Guid CreatedBy { get; init; }
        public DateTime CreatedOn { get; init; }
        public Guid? UpdatedBy { get; init; }
        public DateTime? UpdatedOn { get; init; }
    }
}
