using Shared.Data.Models;
using Shared.Extensions;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace Shared.Helpers
{

    public static class OnBaseXmlFactory
    {
        public static string BuildDocumentOnlyXml(int docId, byte[] fileBytes)
        {
            var req = new SubmitOnBaseDocumentOnly
            {
                RequestID = docId.ToString(),
                FileTypeID = "16",
                Image_Blob = fileBytes
            };
            return req.ToXml();
        }

        public static string BuildDocumentWithKwListXml(DataRow row, int regId, byte[] fileBytes)
        {
            var req = new SubmitOnBaseDocument
            {
                RequestID = row["DOCUMENT_ID"].ToString()!,
                FileTypeID = "16",
                Tax_ID = row["TAX_ID"].ToString()!,
                Request_Type = MapRequestType(Convert.ToInt32(row["WORKFLOW_EVENT_TYPE_ID"])),
                Provider_ID = row["PROVIDER_ID"].ToString()!,
                NPI = row["NPI"].ToString()!,
                Taxonomy = row["TAXONOMY"].ToString()!,
                Zip5 = row["ZIP5"].ToString()!,
                Extended_Zip = row["EXTENDED_ZIP"].ToString()!,
                PDMS_Reg_ID = regId.ToString(),
                Document_Type = row["DOCUMENT_TYPE"].ToString()!,
                Application_Type = row["APPLICATION_TYPE_ID"].ToString()!,
                Image_Blob = fileBytes
            };
            return req.ToXml();
        }

        private static string MapRequestType(int wfEventTypeId)
            => wfEventTypeId switch
            {
                // Mirror: NewReg -> "Initial Enrollment", RevalReg -> "Re-Enrollment", UpdateReg -> "Update Enrollment"
                1 => "Initial Enrollment",
                2 => "Re-Enrollment",
                3 => "Update Enrollment",
                _ => "Not Recognized"
            };
    }

}
