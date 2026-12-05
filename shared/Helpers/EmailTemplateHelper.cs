using Shared.Data.Models;
using Shared.Options;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Helpers
{
    public static class EmailTemplateHelper
    {
        public static Dictionary<string, object> BuildEftErrorFields(
            ProviderContactInfo provider,
            string regId,
            string eftFailureReason,
            NotificationOptions options)
        {
            return new Dictionary<string, object>
            {
                ["REG_ID"] = regId,
                ["PDMSEMAIL"] = options.PdmsEmail,
                ["PDMSURL"] = options.PdmsUrl,
                ["ReturnCodeDescription"] = eftFailureReason,
                ["FROMADDRESS"] = options.FromAddress,
                ["TOADDRESS"] = provider.FormattedToAddress()
            };
        }


        public static async Task<string> RenderTemplateAsync(
            string templatePath,
            IReadOnlyDictionary<string, object> fields,
            CancellationToken ct)
        {
            var template = await File.ReadAllTextAsync(templatePath, ct);

            foreach (var (key, value) in fields)
            {
                template = template.Replace(
                    $"[[{key}]]",
                    value?.ToString() ?? string.Empty,
                    StringComparison.OrdinalIgnoreCase);
            }

            return template;
        }

    }
}
