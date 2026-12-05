using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Helpers
{

    public static class AddressFormatter
    {
        public static string BuildToAddressHtml(
            string contactName,
            string quadrant,
            string address1,
            string address2,
            string cityStateZip,
            string providerName = "",
            string npi = "",
            string medicaidId = "",
            string taxonomy = "",
            string regId = "",
            string dba = "",
            string effectiveDate = "",
            string dateType = "")
        {
            var sb = new StringBuilder();

            // Normalize labels
            medicaidId = !string.IsNullOrWhiteSpace(medicaidId) ? $"Medicaid ID: {medicaidId}" : "";
            taxonomy = !string.IsNullOrWhiteSpace(taxonomy) ? $"Taxonomy: {taxonomy}" : "";
            regId = !string.IsNullOrWhiteSpace(regId) ? $"Registration ID: {regId}" : "";
            dba = !string.IsNullOrWhiteSpace(dba) ? $"DBA: {dba}" : "";
            npi = !string.IsNullOrWhiteSpace(npi) ? $"NPI: {npi}" : "";
            effectiveDate = !string.IsNullOrWhiteSpace(effectiveDate)
                                ? $"{(dateType == "Re-Enrollment Due Date" ? "Re-Enrollment Due Date: " : "Effective Date: ")}{effectiveDate}"
                                : "";

            if (!string.IsNullOrWhiteSpace(quadrant))
                address1 = $"{address1} {quadrant}";

            // ------------------------------------
            // SIMPLE ADDRESS (no provider name)
            // ------------------------------------
            if (string.IsNullOrWhiteSpace(providerName))
            {
                sb.Append($"<p>{contactName}</p>");
                sb.Append($"<p>{address1}</p>");

                if (!string.IsNullOrWhiteSpace(address2))
                    sb.Append($"<p>{address2}</p>");

                sb.Append($"<p>{cityStateZip}</p>");
                return sb.ToString();
            }

            // ------------------------------------
            // DETAILED PROVIDER ADDRESS (table)
            // ------------------------------------
            providerName = $"Provider Name: {providerName}";

            bool dbaUsed = false, taxonomyUsed = false, medicaidUsed = false,
                 effectiveUsed = false, regUsed = false;

            void RightCell(string value)
            {
                sb.Append($"<td style=\"width:50%;text-align:right;font-family:'Arial Narrow';font-size:14pt\">{value}</td></tr>");
            }

            sb.Append($"<tr><td style=\"width:50%;padding-left:0.65in\">{contactName}</td>");
            RightCell(providerName);

            sb.Append($"<tr><td style=\"width:50%;padding-left:0.65in\">{address1}</td>");
            RightCell(npi);

            if (!string.IsNullOrWhiteSpace(address2))
            {
                sb.Append($"<tr><td style=\"width:50%;padding-left:0.65in\">{address2}</td>");

                if (TryAssign(ref dbaUsed, dba, sb)) return sb.ToString();
                if (TryAssign(ref medicaidUsed, medicaidId, sb)) return sb.ToString();
                if (TryAssign(ref taxonomyUsed, taxonomy, sb)) return sb.ToString();
                if (TryAssign(ref effectiveUsed, effectiveDate, sb)) return sb.ToString();
                if (TryAssign(ref regUsed, regId, sb)) return sb.ToString();

                RightCell("");
            }

            sb.Append($"<tr><td style=\"width:50%;padding-left:0.65in\">{cityStateZip}</td>");

            if (TryAssign(ref dbaUsed, dba, sb))
            {
                // value written
            }
            else if (TryAssign(ref medicaidUsed, medicaidId, sb))
            {
            }
            else if (TryAssign(ref taxonomyUsed, taxonomy, sb))
            {
            }
            else if (TryAssign(ref effectiveUsed, effectiveDate, sb))
            {
            }
            else if (TryAssign(ref regUsed, regId, sb))
            {
            }
            else
            {
                FinalEmptyCell(sb);
            }

            AppendRemaining(sb, dba, dbaUsed);
            AppendRemaining(sb, taxonomy, taxonomyUsed);
            AppendRemaining(sb, effectiveDate, effectiveUsed);
            AppendRemaining(sb, regId, regUsed);

            return sb.ToString();
        }

        private static bool TryAssign(ref bool used, string value, StringBuilder sb)
        {
            if (!used && !string.IsNullOrWhiteSpace(value))
            {
                sb.Append($"<td style=\"width:50%;text-align:right;font-family:'Arial Narrow';font-size:14pt\">{value}</td></tr>");
                used = true;
                return true;
            }
            return false;
        }

        private static bool FinalEmptyCell(StringBuilder sb)
        {
            sb.Append("<td style=\"width:50%;text-align:right;font-family:'Arial Narrow';font-size:14pt\"></td></tr>");
            return true;
        }

        private static void AppendRemaining(StringBuilder sb, string value, bool used)
        {
            if (!used && !string.IsNullOrWhiteSpace(value))
            {
                sb.Append("<tr><td></td>");
                sb.Append($"<td style=\"text-align:right\">{value}</td></tr>");
            }
        }
    }

}
