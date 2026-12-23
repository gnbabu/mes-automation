using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestDataModels
{
    public class ProfessionalLicenses
    {
        public string State { get; set; } = "Ohio";
        public string LicenseBoardName { get; set; }="Other";
        public string LicenseNumber { get; set; } = "998941";
        public string EffectiveDate { get; set; } = "12/10/2026";
        public string ExpirationDate { get; set; } = "12/10/2029";

        public string LicenseStatus { get; set; } = "ACTIVE";

        public string filePath { get; set; } = @"TestFiles\SampleAttachment.pdf";
    }
}
