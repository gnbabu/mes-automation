using Automation.Execution.Worker.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Automation.Execution.Worker.Helpers
{
    public static class TestRuntimeDirectoryInitializer
    {
        public static void Initialize(
            IOptions<TestRuntimeSettings> options,
            ILogger logger)
        {
            var settings = options.Value;

            if (string.IsNullOrWhiteSpace(
                settings.SharedRuntimePath))
            {
                throw new InvalidOperationException(
                    "TestRuntimeSettings:SharedRuntimePath is required.");
            }

            if (string.IsNullOrWhiteSpace(
                settings.ExecutionWorkingPath))
            {
                throw new InvalidOperationException(
                    "TestRuntimeSettings:ExecutionWorkingPath is required.");
            }

            Directory.CreateDirectory(
                settings.SharedRuntimePath);

            Directory.CreateDirectory(
                settings.ExecutionWorkingPath);

            logger.LogInformation(
                "Test runtime directories initialized. " +
                "SharedRuntimePath={SharedRuntimePath}, " +
                "ExecutionWorkingPath={ExecutionWorkingPath}",
                settings.SharedRuntimePath,
                settings.ExecutionWorkingPath);
        }
    }
}