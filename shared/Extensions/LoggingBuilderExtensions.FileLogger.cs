
// Shared/Observability/LoggingBuilderExtensions.cs
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shared.Observability;
using Shared.Options;

namespace Shared.Extensions
{
    public static class LoggingBuilderExtensions_FileLogger
    {
        public static ILoggingBuilder AddFileLogger(this ILoggingBuilder builder, IConfiguration config, string sectionName = "FileLogging")
        {
            var options = new FileLoggerOptions();
            var section = config.GetSection(sectionName);
            if (section.Exists())
                section.Bind(options);

            var provider = new FileLoggerProvider(options);
            builder.Services.AddSingleton<ILoggerProvider>(provider);
            return builder;
        }

        public static ILoggingBuilder AddFileLogger(this ILoggingBuilder builder, FileLoggerOptions options)
        {
            var provider = new FileLoggerProvider(options);
            builder.Services.AddSingleton<ILoggerProvider>(provider);
            return builder;
        }
    }
}
