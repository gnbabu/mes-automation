using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class RAMCE_Failed_File_Retry_Entry
    {
        public Guid? MessageId { get; set; }
        public string? FileName { get; set; }
        public string? PlanName { get; set; }
        public string? ErrorMessage { get; set; }
        public Guid CreatedBy { get; set; }
        public Guid UpdatedBy { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime? UpdatedOn { get; set; }
    }
}
