using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Options
{

    public sealed class RabbitMqOptions
    {
        /// <summary>AMQP URI (e.g., amqps://user:pass@host:5671/vhost).</summary>
        public string? Uri { get; set; }

        /// <summary>Optional fields when not using Uri.</summary>
        public string? HostName { get; set; }
        public int Port { get; set; }             // 5672 (AMQP) or 5671 (AMQPS)
        public string? VirtualHost { get; set; }   // default "/"
        public string? UserName { get; set; }
        public string? Password { get; set; }
        public bool SecretsEnabled { get; set; }



        /// <summary>
        /// Default prefetch count for consumers.
        /// Controls max unacked messages per consumer.
        /// </summary>
        public ushort ConsumerPrefetchCount { get; set; } = 5;

        /// <summary>Connection name visible in RabbitMQ management UI.</summary>
        public string? ClientProvidedName { get; set; }

        /// <summary>Heartbeat seconds (default ≈ 60 if not set).</summary>
        public double RequestedHeartbeatSeconds { get; set; }

        /// <summary>Enable automatic connection/channel recovery.</summary>
        public bool AutomaticRecoveryEnabled { get; set; } = true;

        /// <summary>Seconds between recovery attempts.</summary>
        public int NetworkRecoveryIntervalSeconds { get; set; } = 5;

        /// <summary>Recover exchanges/queues/bindings/consumers after reconnect.</summary>
        public bool TopologyRecoveryEnabled { get; set; } = true;

        /// <summary>TLS options (amqps).</summary>
        public TlsOptions Tls { get; set; } = new();
         
        public string? Exchange { get; set; }
        public string? PCWPartnerRoutingKey { get; set; }
        public string? MitsAckRoutingKey { get; set; }
        public string? ProviderReplyRoutingKey { get; set; }
        public string? PSMPartnerRoutingKey { get; set; }
        public string? FIAckRoutingKey { get; set; }
        public string? SPBMAckRoutingKey { get; set; }
        public string? PSMPortalAckRoutingKey { get; set; }
        public string? PCWPortalAckRoutingKey { get; set; }
        public string? EVVAckRoutingKey { get; set; }
        public string? ProviderRegReplyRoutingKey { get; set; }
        public string? HealthCheckRoutingKey { get; set; }
        public string? PNMEligibilityRoutingKey { get; set; }
        public string? PNMHospiceRoutingKey { get; set; }
        public string? PNMClaimsRoutingKey { get; set; }
        public string? PNMPriorAuthRoutingKey { get; set; }
        public string? PNMProvFinancialRoutingKey { get; set; }

        public string? RAMCEAnthemQueueRoutingKey { get; set; }
        public string? RAMCEAnthemExtractorRoutingKey { get; set; }
        public string? RAMCEAnthemUploaderRoutingKey { get; set; }

        public string? RAMCECareSourceQueueRoutingKey { get; set; }
        public string? RAMCECareSourceExtractorRoutingKey { get; set; }
        public string? RAMCECareSourceUploaderRoutingKey { get; set; }

        public string? RAMCEAetnaQueueRoutingKey { get; set; }
        public string? RAMCEAetnaExtractorRoutingKey { get; set; }
        public string? RAMCEAetnaUploaderRoutingKey { get; set; }

        public string? RAMCEAmeriHealthQueueRoutingKey { get; set; }
        public string? RAMCEAmeriHealthExtractorRoutingKey { get; set; }
        public string? RAMCEAmeriHealthUploaderRoutingKey { get; set; }

        public string? RAMCEMolinaQueueRoutingKey { get; set; }
        public string? RAMCEMolinaExtractorRoutingKey { get; set; }
        public string? RAMCEMolinaUploaderRoutingKey { get; set; }

        public string? RAMCEUnitedHealthCQueueRoutingKey { get; set; }
        public string? RAMCEUnitedHealthCExtractorRoutingKey { get; set; }
        public string? RAMCEUnitedHealthCUploaderRoutingKey { get; set; }

        public string? RAMCEBuckeyeQueueRoutingKey { get; set; }
        public string? RAMCEBuckeyeExtractorRoutingKey { get; set; }
        public string? RAMCEBuckeyeUploaderRoutingKey { get; set; }

        public string? RAMCEHumanaQueueRoutingKey { get; set; }
        public string? RAMCEHumanaExtractorRoutingKey { get; set; }
        public string? RAMCEHumanaUploaderRoutingKey { get; set; }

        public string? ProviderRegisterQRoutingKey { get; set; }
        public string? AutomationRoutingKey { get; set; }
        public string? TestSuiteRoutingKey { get; set; }
        public string? ExecutionRoutingKey { get; set; }
        public string? ScheduleRoutingKey { get; set; }

        public string WorkflowReportRoutingKey { get; set; } = "automation.workflow.report.requested";

    }


}
