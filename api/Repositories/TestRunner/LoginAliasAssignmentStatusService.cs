using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.TestRunner
{
    public class LoginAliasAssignmentStatusService
    {
        private readonly ILoginUserRepository _repository;

        public LoginAliasAssignmentStatusService(
            ILoginUserRepository repository)
        {
            _repository = repository;
        }

        public async Task PopulateStatusesAsync(
            IEnumerable<LoginAliasTestCaseAssignmentModel> assignments,
            Guid portalUserId)
        {
            foreach (var assignment in assignments)
            {
                var metadata = new RequiredLoginMetadataModel
                {
                    TestCaseAssignmentId =
                        assignment.AssignmentTestCaseId,

                    TestCaseId =
                        assignment.TestCaseId,

                    TestCaseName =
                        assignment.TestCaseName,

                    TestSuiteId =
                        assignment.TestSuiteId,

                    ActiveLocationPath =
                        assignment.ActiveLocationPath,

                    EntryAssembly =
                        assignment.EntryAssembly,

                    EntryClass =
                        assignment.EntryClass,

                    EntryMethod =
                        assignment.EntryMethod
                };

                /*
                 * Discover required aliases from
                 * the active TestSuite DLL.
                 */
                var requiredAliases =
                    RequiredLoginDiscoveryService.Discover(
                        metadata);

                /*
                 * Retrieve saved login bindings.
                 */
                var assignedLogins =
                    await _repository.GetAssignedLoginAliasesAsync(
                        assignment.AssignmentTestCaseId,
                        portalUserId);

                /*
                 * Only active accounts count.
                 */
                var activeAliases =
                    assignedLogins
                        .Where(x => x.IsActive)
                        .Select(x => x.LoginAlias)
                        .ToHashSet(
                            StringComparer.OrdinalIgnoreCase);

                var requiredCount =
                    requiredAliases.Count;

                var assignedCount =
                    requiredAliases.Count(
                        alias => activeAliases.Contains(alias));

                var remainingCount =
                    requiredCount - assignedCount;

                assignment.RequiredLoginCount =
                    requiredCount;

                assignment.AssignedLoginCount =
                    assignedCount;

                assignment.RemainingLoginCount =
                    remainingCount;

                assignment.IsComplete =
                    remainingCount == 0;

                assignment.AssignmentStatus =
                    requiredCount == 0
                        ? "NoLoginRequired"
                        : assignedCount == requiredCount
                            ? "Complete"
                            : assignedCount > 0
                                ? "Partial"
                                : "NotAssigned";
            }
        }
    }
}