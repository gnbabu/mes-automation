using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestDataModels
{
    public class ProviderContactInfo
    {
        public string PrimaryContactName { get; set; } = "ANTHONY ALLEN";
        public string Title { get; set; }
        public string Address1 { get; set; } = "3580 N HIGH ST";
        public string Address2 { get; set; }
        public string City { get; set; } = "COLUMBUS";
        public string County { get; set; } = "Franklin County";
        public string State { get; set; } = "OH";
        public string Zipcode { get; set; } = "43214";
        public string ZipcodeExt { get; set; }
        public string Phone1 { get; set; } = "2342424242";
        public string Phone1Ext { get; set; }
        public string Phone2 { get; set; }
        public string Phone2Ext { get; set; }
        public string EmailAddress1 { get; set; } = "testemail@maximus.com";
        public string EmailAddress2 { get; set; }
        public string Phone1MessageDisclaimer { get; set; }
        public string Phone2MessageDisclaimer { get; set; }
    }
}
