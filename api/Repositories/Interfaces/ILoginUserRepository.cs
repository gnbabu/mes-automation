using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface ILoginUserRepository
    {
        Task<int> CreateAsync(LoginUserRequestDto request);

        // Self-service ownership: each returns false (0 rows affected) instead of
        // throwing when the caller's portalUserId doesn't own the row - lets the
        // controller distinguish "not found" vs "not yours" and return 403.
        Task<bool> UpdateAsync(LoginUserRequestDto request, Guid portalUserId);
        Task<bool> SoftDeleteAsync(int loginUserId, Guid portalUserId, Guid? modifiedBy = null);
        Task<bool> HardDeleteAsync(int loginUserId, Guid portalUserId);

        // Unfiltered - every login user for the environment, any owner. Used only by
        // Run Now/Schedule's dropdown resolution before this self-service change; kept
        // as-is/unused-but-available rather than removed.
        Task<IEnumerable<LoginUserModel>> GetByEnvironmentAsync(int environmentId);

        // Ownership-filtered - used only by the self-service Credential Configuration
        // screen and (after this change) Run Now/Schedule's own dropdown resolution.
        Task<IEnumerable<LoginUserModel>> GetByEnvironmentAndPortalUserAsync(int environmentId, Guid portalUserId);

        // The only methods that ever return a decrypted password.
        Task<LoginUserCredentials?> GetCredentialsAsync(int loginUserId);

        // Added so callers (currently just the audit log instrumentation in
        // LoginUserController) that only have a LoginUserId - not an EnvironmentId +
        // PortalUserId pair - can still look up a readable name. Never returns a
        // password.
        Task<LoginUserModel?> GetByIdAsync(int loginUserId);

        // Used only by BaseFeatureFixture.LoginByProfile's mid-test role-switch - a
        // genuinely different, unattended use case from the initial Run Now/Schedule
        // login (see usp_LoginUserResolveByRole).
        Task<LoginUserCredentials?> ResolveByRoleAsync(int environmentId, string userRole);

        Task<IEnumerable<AuthenticationTypeModel>> GetAuthenticationTypesAsync();

        Task<IEnumerable<CredentialReleaseOptionModel>> GetCredentialReleasesAsync(
                int environmentId,
                int loginUserId);

        Task<IEnumerable<CredentialTestCaseAssignmentModel>> GetTestCaseAssignmentsAsync(
                int environmentId,
                int releaseId,
                int selectedLoginUserId,
                Guid portalUserId);

        Task<bool> SaveTestCaseAssignmentsAsync(
            LoginUserTestCaseAssignmentRequest request,
            Guid portalUserId,
            Guid modifiedBy);

        Task<CredentialConfigurationSummaryModel> GetConfigurationSummaryAsync(
            int environmentId,
            Guid portalUserId);

        Task<LoginUserCredentials?> GetCredentialsByTestCaseAssignmentAsync(
            int testCaseAssignmentId,
            string? userRole);

        Task<IEnumerable<LoginUserRoleModel>> GetLoginUserRolesAsync();

        Task<bool> UpdateSecretIdAsync(
            int loginUserId,
            string secretId,
            Guid modifiedBy);

        Task<string?> GetSecretIdAsync(int loginUserId);

        Task<RequiredLoginMetadataModel?> GetRequiredLoginMetadataAsync(
            int testCaseAssignmentId,
            Guid portalUserId);

        Task<IEnumerable<AssignedLoginAliasModel>> GetAssignedLoginAliasesAsync(
            int testCaseAssignmentId,
            Guid portalUserId);

        Task SaveLoginAliasAssignmentsAsync(
            int testCaseAssignmentId,
            Guid portalUserId,
            Guid modifiedBy,
            IReadOnlyList<LoginAliasAssignmentItem> bindings);

        Task<IEnumerable<CredentialReleaseOptionModel>> GetAssignmentReleasesAsync(
            int environmentId,
            Guid portalUserId);

        Task<LoginAliasTestCaseAssignmentPagedResult> GetAssignmentsByReleaseAsync(
            int environmentId,
            int releaseId,
            Guid portalUserId,
            int pageNumber,
            int pageSize,
            string? search);

        Task<ResolvedLoginAliasModel?> ResolveLoginAliasAsync(
            int testCaseAssignmentId,
            string loginAlias);
    }
}
