using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class SoapSendOptions
    {
        /// <summary>SOAP action header value.</summary>
        public string SoapAction { get; init; } = string.Empty;

        /// <summary>Business operation name (for logging/telemetry).</summary>
        public string OperationName { get; init; } = string.Empty;

        /// <summary>The expected root element name of the response body.</summary>
        public string ResponseRootName { get; init; } = string.Empty;

        /// <summary>XML namespace for the SOAP body payload.</summary>
        public string BodyNamespace { get; init; } = string.Empty;

        /// <summary>Username for WS-Security UsernameToken.</summary>
        public string? UserName { get; init; }

        /// <summary>Password for WS-Security UsernameToken.</summary>
        public string? Password { get; init; }

        /// <summary>Use SOAP 1.2 if true; otherwise SOAP 1.1.</summary>
        public bool UseSoap12 { get; init; } = false;

        /// <summary>Timeout, retries, headers, etc. can be added later without breaking call sites.</summary>
        // public TimeSpan? Timeout { get; init; }
        // public IDictionary<string, string>? ExtraHeaders { get; init; }
    }
}
