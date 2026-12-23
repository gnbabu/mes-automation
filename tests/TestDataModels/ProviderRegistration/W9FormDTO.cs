using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestDataModels
{
    public class W9FormDTO
    {
        public string CategoryType { get; set; } = "Other";
        public string FormType { get; set; }
        public string FilePath { get; set; } = @"TestFiles\SampleAttachment.pdf";
    }
}
