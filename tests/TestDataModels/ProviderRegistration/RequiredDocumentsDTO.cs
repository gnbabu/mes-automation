using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestDataModels
{
    public class RequiredDocumentsDTO
    {
        public string AddDetailsOnPage { get; set; } = "false";
        public string FilePath { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
    }
}
