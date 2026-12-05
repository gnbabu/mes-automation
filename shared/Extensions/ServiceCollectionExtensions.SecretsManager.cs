
using System;
using Amazon;
using Amazon.SecretsManager;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Common;
using Shared.Data.Interfaces;

namespace Shared.Common
{
    /// <summary>
    /// DI extension to register AWS Secrets Manager helper using:
    ///  - SecretsManagerRegion
    ///  - SecretsManagerDictionary
    ///  - SecretsManagerKey
    /// </summary>
    public static class ServiceCollectionExtensions_SecretsManager
    {
        public static IServiceCollection AddSecretsManagerHelper(this IServiceCollection services, IConfiguration config)
        {
            if (services is null) throw new ArgumentNullException(nameof(services));
            if (config is null) throw new ArgumentNullException(nameof(config));

            var regionName = config["SecretsManagerRegion"] ?? "us-east-1";
            var region = RegionEndpoint.GetBySystemName(regionName);

            services.AddSingleton<IAmazonSecretsManager>(_ => new AmazonSecretsManagerClient(region));

            // Helper with default 10-minute cache TTL
            services.AddSingleton<ISecretsManagerHelper>(sp =>
            {
                var client = sp.GetRequiredService<IAmazonSecretsManager>();
                return new AwsSecretsManagerHelper(config, client, TimeSpan.FromMinutes(10));
            });

            return services;
        }
    }
}
