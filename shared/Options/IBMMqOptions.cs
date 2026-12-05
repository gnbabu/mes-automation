using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Options
{
    public sealed class IBMMqOptions
    {
        public string QueueManager { get; set; } = "";
        public string Channel { get; set; } = "";
        public string Host { get; set; } = "";
        public string UserNameKey { get; set; } = "";
        public string PassWordKey { get; set; } = "";


        public string? EffectivePort { get; set; }

        public int Port =>
            string.IsNullOrWhiteSpace(EffectivePort) ? 1414 : int.Parse(EffectivePort);

        public string EVVQueueName { get; set; } = "";

        // TLS/SSL
        public string CipherSpec { get; set; } = "";     // e.g., "TLS_RSA_WITH_AES_256_GCM_SHA384"
        public string CertificateStore { get; set; } = "*SYSTEM"; // IBM format: "*SYSTEM" / "*USER"
        public string? CertificateLabel { get; set; }     // optional client cert label
        public string? SslKeyRepository { get; set; }     // optional KDB repository path

        // Auth (MQCSP user/pass)
        public bool EnableMQCSP { get; set; } = true;

        // Receive
        public int GetWaitTimeoutSeconds { get; set; } = 5; // wait interval for MQGMO_WAIT
    }
}
