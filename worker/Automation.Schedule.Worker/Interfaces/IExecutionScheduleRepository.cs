using Automation.Schedule.Worker.Models;

namespace Automation.Schedule.Worker.Interfaces
{
    public interface IExecutionScheduleRepository
    {
        Task<List<ExecutionSchedule>>
            GetDueSchedulesAsync();

        Task<int> CreateExecutionAsync(
            ExecutionSchedule schedule,
            DateTime scheduledRunDateTime);

        Task UpdateNextRunAsync(
            int executionScheduleId,
            DateTime lastRunDateTime,
            DateTime? nextRunDateTime,
            bool isActive);
    }
}