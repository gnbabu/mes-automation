using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestDataModels
{
    public class MspSupplementalInfo
    {
        public int REG_MSP_SUPPLEMENTAL_INFO_ID { get; set; }
        public int REG_ID { get; set; }
        public int MEDICAIDID { get; set;  }
        public string PRIMARY_COORDINATOR_NAME { get; set; } = string.Empty;
        public string PRIMARY_COORDINATOR_TITLE { get; set; } = string.Empty;
        public string PRIMARY_COORDINATOR_EMAIL { get; set; } = string.Empty;

        public string SECONDARY_COORDINATOR_NAME { get; set; } = string.Empty;
        public string SECONDARY_COORDINATOR_TITLE { get; set; } = string.Empty;
        public string SECONDARY_COORDINATOR_EMAIL { get; set; } = string.Empty;

        public string IRN { get; set; } = string.Empty;
        public string BILLING_AGENT { get; set; } = string.Empty;

        public int ORG_TYPE_ID { get; set; }
    }
    public class MspSupplementalInfoReportSearch
    {
        public string MEDICAIDID { get; set; } = "0000004";
        public string IRN { get; set; } = "123456";

    }

    //public class MspSupplementalGridRow
    //{
    //    public string MedId { get; set; } = string.Empty;
    //    public string Irn { get; set; } = string.Empty;

    //    public string PrimaryCoordinatorName { get; set; } = string.Empty;
    //    public string PrimaryCoordinatorTitle { get; set; } = string.Empty;
    //    public string PrimaryCoordinatorEmail { get; set; } = string.Empty;

    //    public string SecondaryCoordinatorName { get; set; } = string.Empty;
    //    public string SecondaryCoordinatorTitle { get; set; } = string.Empty;
    //    public string SecondaryCoordinatorEmail { get; set; } = string.Empty;

    //    public string OrgType { get; set; } = string.Empty;
    //}
}
