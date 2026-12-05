using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Data.Interfaces;
using Shared.Data.Repositories;
using Shared.Options;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Extensions
{
    public static class RabbitMqServiceCollectionExtensions
    {
        /// <summary>Registers IRabbitMqClient as a singleton with options bound from "RabbitMQ".</summary>
        public static IServiceCollection AddSharedRabbitMqClient(this IServiceCollection services, IConfiguration config)
        {
            services.Configure<RabbitMqOptions>(config.GetSection("RabbitMQ"));
            services.AddSingleton<IRabbitMqClient, RabbitMqClientRepository>();
            return services;
        }
    }

}
