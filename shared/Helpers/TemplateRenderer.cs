using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Shared.Helpers
{
    public static class TemplateRenderer
    {
        /// <summary>
        /// Renders an HTML template by replacing [[FIELD]] tokens
        /// with values from the supplied dictionary.
        /// </summary>
        public static async Task<string> RenderAsync(
            string templatePath,
            IReadOnlyDictionary<string, object> fields,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(templatePath))
                throw new ArgumentException("Template path is required", nameof(templatePath));

            if (!File.Exists(templatePath))
                throw new FileNotFoundException(
                    $"Template file not found: {templatePath}",
                    templatePath);

            // Load full template (HTML)
            var content = await File.ReadAllTextAsync(templatePath, ct);

            // Replace tokens like [[FIELD_NAME]]
            foreach (var (key, value) in fields)
            {
                content = content.Replace(
                    $"[[{key}]]",
                    value?.ToString() ?? string.Empty,
                    StringComparison.OrdinalIgnoreCase);
            }

            return content;
        }
    }
}