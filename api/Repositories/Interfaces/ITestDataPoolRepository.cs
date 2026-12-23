using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface ITestDataPoolRepository
    {
        Task<TestDataPoolInfo?> GetPoolAsync(
            int environmentId,
            string poolCode);

        Task<TestDataPoolImportResult> ImportAsync(
            int testDataPoolId,
            string recordsJson,
            Guid userId);

        Task<TestDataPoolStatus?> GetStatusAsync(
            int testDataPoolId,
            int environmentId);

        Task<IReadOnlyList<TestDataPoolStatus>> GetByEnvironmentAsync(
            int environmentId);

        Task<TestDataPoolConfiguration> SaveConfigurationAsync(
            TestDataPoolConfigurationSaveRequest request,
            Guid userId);

        Task<IReadOnlyList<TestDataPoolConfiguration>> GetConfigurationsAsync(
            int testCaseAssignmentId,
            int environmentId,
            Guid userId);

        Task<bool> ValidateExecutionAsync(
            int executionId,
            int testCaseAssignmentId,
            int environmentId);

        Task<TestDataPoolReservationResult> ReserveAsync(
            int executionId,
            int testCaseAssignmentId,
            int environmentId,
            string poolCode,
            string scenarioPath);

        Task<TestDataPoolRecord> InsertRecordAsync(
            int testDataPoolId,
            string recordKey,
            string dataJson,
            Guid userId);

        Task<TestDataPoolRecord> UpdateRecordAsync(
            int testDataPoolId,
            long testDataPoolRecordId,
            string dataJson,
            Guid userId);

        Task<TestDataPoolRecordDeleteResult> DeleteRecordAsync(
            int testDataPoolId,
            long testDataPoolRecordId,
            Guid userId);

        Task<TestDataPoolRecordPagedResult> GetRecordsPagedAsync(
            int testDataPoolId,
            int pageNumber,
            int pageSize,
            string? search);

        Task<TestDataPoolRecordResetResult> ResetStatusAsync(
            int testDataPoolId,
            long? testDataPoolRecordId,
            Guid userId);
    }
}