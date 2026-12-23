using NUnit.Framework;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;

namespace Selenium.BaseComponents.Ohid
{
    public abstract class OhidFeatureFixture : BaseFeatureFixture
    {
        protected OhidFeatureFixture()
            : base()
        {
        }

        protected void LogOhidStep(
            string stepName,
            string message)
        {
            if (!LocalRun.IsActive)
            {
                TestContext.WriteLine(
                    $"[OH|ID] {stepName}: {message}");
            }

            if (
                (ExecutionId <= 0 ||
                 TestCaseAssignmentId <= 0)
                && !LocalRun.IsActive
            )
            {
                return;
            }

            APIGateway.SaveTestCaseLog(
                new TestCaseExecutionLog
                {
                    ExecutionId = ExecutionId,
                    TestCaseAssignmentId =
                        TestCaseAssignmentId,
                    StepName = stepName,
                    LogMessage = message,
                    LogLevel = TestCaseLogLevel.Info,
                    ExecutionStatus =
                        ExecutionStatus.InProgress
                });
        }
    }
}