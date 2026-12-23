using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestDataModels
{
    public class NewProviderDTO
    {
        public string FirstName { get; set; } = "CECILE";
        public string MiddleName { get; set; } = "";
        public string LastName { get; set; } = "LOCKE";
        public string TaxID { get; set; } = "1003024225";
        public string NPI { get; set; } = "1003024225";
        public string Gender { get; set; } = "Female";
        public string DateofBirth { get; set; } = "06/06/1986";
        public string Zipcode { get; set; }
        public string ZipcodeExt { get; set; }
        public string Taxonomy { get; set; } = "";

        public string ProviderType { get; set; }

        public string AutomationAPI { get; set; }
    }
}
