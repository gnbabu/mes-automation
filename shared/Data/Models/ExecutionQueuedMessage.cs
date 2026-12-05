using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Data.Models
{
    public class ExecutionQueuedMessage
    {
        public Guid MessageId { get; set; }

        public int ExecutionId { get; set; }

        public DateTime CreatedDateTime { get; set; }
    }
}
