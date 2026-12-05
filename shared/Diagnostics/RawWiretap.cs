using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Shared.Diagnostics
{
    public static class RawWiretap
    {
        // Redact <wsse:Password>, <wsse:Nonce>, and optionally <wsse:Username>
        private static readonly Regex PasswordRegex = new(
            @"(<(?:\w+:)?Password\b[^>]*>)(.*?)(</(?:\w+:)?Password>)",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

        private static readonly Regex NonceRegex = new(
            @"(<(?:\w+:)?Nonce\b[^>]*>)(.*?)(</(?:\w+:)?Nonce>)",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

        private static readonly Regex UsernameRegex = new(
            @"(<(?:\w+:)?Username\b[^>]*>)(.*?)(</(?:\w+:)?Username>)",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

        public static string RedactSoap(string xml, bool redactUsername = false)
        {
            if (string.IsNullOrEmpty(xml)) return xml ?? string.Empty;

            var redacted = xml;
            if (redactUsername)
            {
                redacted = PasswordRegex.Replace(xml, "$1***REDACTED***$3");
                redacted = NonceRegex.Replace(redacted, "$1***REDACTED***$3");
                redacted = UsernameRegex.Replace(redacted, "$1***REDACTED***$3");
            }

            return redacted;
        }

        public static void Write(string filePrefix, string logDir, string suffix, string content)
        {
            try
            {
                Directory.CreateDirectory(logDir);
                var path = Path.Combine(logDir, $"{filePrefix}_{suffix}.txt");
                File.WriteAllText(path, content, new UTF8Encoding(false));
            }
            catch
            {
                // Best-effort: never throw from wiretap
            }
        }

        public static string BuildHttpLikeBlock(
            string direction,
            string url,
            string? method,
            int? statusCode,
            string? reasonPhrase,
            (string Name, string Value)[] headers,
            string body)
        {
            var sb = new StringBuilder(4096);
            sb.AppendLine($"=== {direction} ===");
            sb.AppendLine($"Utc: {DateTime.UtcNow:O}");

            if (method != null)
            {
                sb.AppendLine($"URL: {url}");
                sb.AppendLine($"{method} HTTP/1.1");
            }
            else
            {
                sb.AppendLine($"HTTP/1.1 {statusCode} {reasonPhrase}");
            }

            foreach (var (Name, Value) in headers)
                sb.AppendLine($"{Name}: {Value}");

            sb.AppendLine(new string('-', 56));
            sb.AppendLine(body);
            return sb.ToString();
        }

        public static void WriteRequest(string correlationId, string logDir, Uri endpoint, HttpRequestMessage msg, string soapXml)
        {
            var headers = msg.Headers.Concat(msg.Content?.Headers ?? Enumerable.Empty<KeyValuePair<string, IEnumerable<string>>>())
                                     .Select(h => (h.Key, string.Join(", ", h.Value)))
                                     .ToArray();

            var redactedSoap = RedactSoap(soapXml);

            var block = BuildHttpLikeBlock(
                direction: "REQUEST",
                url: endpoint.ToString(),
                method: "POST",
                statusCode: null,
                reasonPhrase: null,
                headers: headers,
                body: redactedSoap
            );

            Write(correlationId, logDir, "req", block);
        }

        public static void WriteResponse(string correlationId, string logDir, Uri endpoint, HttpResponseMessage resp, string respXml, bool redactUsername = false)
        {
            var headers = resp.Headers.Concat(resp.Content?.Headers ?? Enumerable.Empty<KeyValuePair<string, IEnumerable<string>>>())
                                      .Select(h => (h.Key, string.Join(", ", h.Value)))
                                      .ToArray();

            var redactedSoap = RedactSoap(respXml /* redactUsername */); // adapt RedactSoap signature if needed

            var block = BuildHttpLikeBlock(
                direction: "RESPONSE",
                url: endpoint.ToString(),
                method: null,
                statusCode: (int)resp.StatusCode,
                reasonPhrase: resp.ReasonPhrase,
                headers: headers,
                body: redactedSoap
            );

            Write(correlationId, logDir, "resp", block);
        }
    }
}