using System;
using System.Collections.Generic;
using System.Net.Security;
using System.Text;

namespace Shared.Options
{
    public sealed class TlsOptions
    {
        public bool Enabled { get; set; }
        /// <summary>Expected server name (CN/SAN) in broker cert.</summary>
        public string? ServerName { get; set; }
        /// <summary>Client certificate path (.p12/.pfx) if mutual TLS.</summary>
        public string? CertPath { get; set; }
        public string? CertPassphrase { get; set; }
        /// <summary>Prefer None in production; relax only for testing.</summary>
        public SslPolicyErrors AcceptablePolicyErrors { get; set; } = SslPolicyErrors.None;
        public bool CheckCertificateRevocation { get; set; } = false;
    }


}
