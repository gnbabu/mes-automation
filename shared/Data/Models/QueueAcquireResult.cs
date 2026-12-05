using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public class QueueAcquireResult
    {
        public bool Success { get; set; }
        public Guid? MessageId { get; set; }
    }
}
