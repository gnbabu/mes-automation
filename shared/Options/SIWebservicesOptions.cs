using System;

namespace Shared.Options
{
    public enum HttpAuthMode
    {
        None = 0,   // http + no security
        Basic = 1   // http + Basic auth (TransportCredentialOnly)
        // You can add Windows later if needed.
    }

    public sealed class SIWebservicesOptions
    {
        public string EndpointAddress { get; init; } = "";
        public string SOAPAction { get; set; } = "";
        public string BodyNS { get; set; } = "";

        public string UsernameKey { get; init; } = string.Empty;
        public string PasswordKey { get; init; } = string.Empty;

        public TimeSpan OpenTimeout { get; init; } = TimeSpan.FromSeconds(15);
        public TimeSpan SendTimeout { get; init; } = TimeSpan.FromSeconds(60);
        public TimeSpan ReceiveTimeout { get; init; } = TimeSpan.FromSeconds(60);

        // NEW: allow http in lower envs (off by default)
        public bool AllowHttp { get; init; } = false;

        // NEW: which auth to use when the endpoint is http://
        public HttpAuthMode HttpAuthentication { get; init; } = HttpAuthMode.None;
        public string ClientCertificateThumbprint { get; init; } = string.Empty;

        public string ClientCertSubjectDistinguishedName { get; init; } = string.Empty;
        public string? ClientPfxPath { get; set; }
        public string? ClientPfxPassword { get; set; }

        public bool ForceCustomWsSecurityHeader { get; init; } = false;
        public bool WssePasswordText { get; init; } = true;   // true => PasswordText, false => PasswordDigest
        public bool WsseIncludeNonce { get; init; } = true;
        public bool WsseIncludeCreated { get; init; } = true;
        public bool AllowWireTap { get; init; } = false;
        public string WireTapLogPath { get; set; } = "";

    }
}