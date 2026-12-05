using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Shared.Helpers
{

    public static class TextSanitizer
    {
        private static readonly Regex HtmlTagRegex =
            new Regex("<.*?>", RegexOptions.Compiled | RegexOptions.Singleline);

        /// <summary>
        /// Removes HTML tags and decodes HTML entities.
        /// Intended for SMS / plain-text scenarios.
        /// </summary>
        public static string StripHtml(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            // 1️⃣ Remove HTML tags
            var noTags = HtmlTagRegex.Replace(input, string.Empty);

            // 2️⃣ Decode HTML entities (e.g. &amp; → &)
            var decoded = WebUtility.HtmlDecode(noTags);

            // 3️⃣ Normalize whitespace
            return decoded.Trim();
        }
    }
}
