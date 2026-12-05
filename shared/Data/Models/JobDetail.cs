using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public class JobDetail
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public bool IsActive { get; set; }
        public TimeSpan StartTime { get; set; }
        public DateTime? LastRan { get; set; }
    }
}
