using Microsoft.Extensions.Configuration;
using System.Reflection;

namespace Selenium.BaseComponents
{
    public class SettingsReader
    {
        private readonly IConfiguration _configuration;

        public SettingsReader()
        {
            // Resolve configuration relative to the Selenium assembly.
            // This is important for isolated NUnit execution.
            var assemblyDirectory = Path.GetDirectoryName(
                Assembly.GetExecutingAssembly().Location)
                ?? throw new InvalidOperationException(
                    "Unable to determine Selenium assembly directory.");

            // Default to Local when DOTNET_ENVIRONMENT is not configured.
            var environment =
                Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                ?? "Local";

            _configuration = new ConfigurationBuilder()
                .SetBasePath(assemblyDirectory)
                .AddJsonFile(
                    "appSettings.json",
                    optional: false,
                    reloadOnChange: false)
                .AddJsonFile(
                    $"appSettings.{environment}.json",
                    optional: true,
                    reloadOnChange: false)
                .AddEnvironmentVariables()
                .Build();
        }

        public string GetSetting(string key)
        {
            return _configuration[key];
        }
    }
}