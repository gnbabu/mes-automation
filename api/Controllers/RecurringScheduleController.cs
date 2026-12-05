using AutomationAPI.Repositories;
using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace AutomationAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RecurringScheduleController : ControllerBase
    {
        private readonly IRecurringScheduleRepository _repo;
        private readonly ITestCaseAssignmentRepository _assignmentRepo;
        private readonly IActivityLogService _auditLog;
        private readonly ILogger<RecurringScheduleController> _logger;

        public RecurringScheduleController(
            IRecurringScheduleRepository repo,
            ITestCaseAssignmentRepository assignmentRepo,
            IActivityLogService auditLog,
            ILogger<RecurringScheduleController> logger)
        {
            _repo = repo;
            _assignmentRepo = assignmentRepo;
            _auditLog = auditLog;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var schedules = await _repo.GetAllAsync();
                return Ok(schedules);
            }
            catch(Exception ex)
            {
                _logger.LogError(
                ex,
                "Error fetching all recurring schedule.");

                return StatusCode(
                    500,
                    "An unexpected error occurred while creating the recurring schedule.");
            }
        }

        [HttpGet("assignments")]
        public async Task<IActionResult> GetAssignmentOptions()
        {
            var options = await _repo.GetAssignmentOptionsAsync();
            return Ok(options);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                var schedule = await _repo.GetByIdAsync(id);
                if (schedule == null)
                    return NotFound();
                return Ok(schedule);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    "An unexpected error occurred while creating the execution schedule.");
            }
        }

        [HttpGet("{id:int}/execution-history")]
        public async Task<IActionResult> GetExecutionHistory(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(
                        "ExecutionScheduleId must be valid.");
                }

                var existing =
                    await _repo
                        .CheckExecutionScheduleExistsById(id);

                if (existing == null)
                {
                    return NotFound(
                        "The recurring schedule was not found.");
                }

                var history =
                    await _repo.GetExecutionHistoryAsync(id);

                return Ok(history);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error retrieving execution history " +
                    "for ExecutionScheduleId {ExecutionScheduleId}",
                    id);

                return StatusCode(
                    500,
                    "An unexpected error occurred while " +
                    "retrieving recurring schedule history.");
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            [FromBody] RecurringScheduleRequest request)
        {
            try
            {
                if (request == null)
                    return BadRequest("Request is required.");

                if (request.ExecutionTypeId <= 0)
                    return BadRequest("ExecutionType is required.");

                if (request.TargetIds == null ||
                    request.TargetIds.Count == 0)
                {
                    return BadRequest("At least one TargetId is required.");
                }

                if (request.EnvironmentId <= 0)
                    return BadRequest("EnvironmentId is required.");

                var userGuidClaim = User.FindFirst("UserGuid")?.Value;

                if (
                    !Guid.TryParse(
                        userGuidClaim,
                        out var createdBy)
                )
                {
                    return Unauthorized();
                }

                var validationError = await ValidateRecurrenceAsync(request);

                if (!string.IsNullOrWhiteSpace(validationError))
                {
                    return BadRequest(validationError);
                }

                string? intervalUnitName = null;

                if (
                    request.RecurrenceType.Equals(
                        "Interval",
                        StringComparison.OrdinalIgnoreCase)
                )
                {
                    intervalUnitName =
                        await _repo.GetIntervalUnitNameAsync(
                            request.IntervalUnitId!.Value);

                    if (string.IsNullOrWhiteSpace(intervalUnitName))
                    {
                        return BadRequest(
                            "The selected IntervalUnitId is invalid.");
                    }
                }


                var nextRunDate =
                    RecurrenceCalculator.ComputeNextRunDate(
                        request.RecurrenceType,
                        request.DaysOfWeek,
                        request.DayOfMonth,
                        request.IntervalValue,
                        intervalUnitName,
                        request.TimeOfDay,
                        DateTime.Now);

                var scheduleIds = new List<int>();

                foreach (var targetId in request.TargetIds.Distinct())
                {
                    var id =
                        await _repo.CreateAsync(
                            request.ExecutionTypeId,
                            targetId,
                            request.EnvironmentId,
                            request.RecurrenceType,
                            request.DaysOfWeek,
                            request.DayOfMonth,
                            request.IntervalValue,
                            request.IntervalUnitId,
                            request.TimeOfDay,
                            request.Browser,
                            request.EndDate,
                            request.Notes,
                            request.NotifyOnFailure,
                            request.NotifyOnCompletion,
                            request.NotifyOnStart,
                            nextRunDate,
                            createdBy);

                    scheduleIds.Add(id);
                }

                return Ok(new
                {
                    RecurringScheduleIds = scheduleIds,
                    CreatedCount = scheduleIds.Count
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error creating recurring schedule. ExecutionType={ExecutionTypeId}, TargetIds={TargetIds}",
                    request?.ExecutionTypeId,
                    request?.TargetIds == null
                        ? string.Empty
                        : string.Join(",", request.TargetIds));

                return StatusCode(
                    500,
                    "An unexpected error occurred while creating the execution schedule.");
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(
            int id,
            [FromBody] RecurringScheduleRequest request)
        {
            try
            {
                var validationError = await ValidateRecurrenceAsync(request);

                if (!string.IsNullOrWhiteSpace(validationError))
                {
                    return BadRequest(validationError);
                }

                var userGuidClaim = User.FindFirst("UserGuid")?.Value;

                if (
                    !Guid.TryParse(
                        userGuidClaim,
                        out var modifiedBy)
                )
                {
                    return Unauthorized();
                }

                var existing = await _repo.GetByIdAsync(id);

                if (existing == null)
                    return NotFound();

                string? intervalUnitName = null;

                if (
                    request.RecurrenceType.Equals(
                        "Interval",
                        StringComparison.OrdinalIgnoreCase)
                )
                {
                    intervalUnitName =
                        await _repo.GetIntervalUnitNameAsync(
                            request.IntervalUnitId!.Value);

                    if (string.IsNullOrWhiteSpace(intervalUnitName))
                    {
                        return BadRequest(
                            "The selected IntervalUnitId is invalid.");
                    }
                }

                var nextRunDate =
                    RecurrenceCalculator.ComputeNextRunDate(
                        request.RecurrenceType,
                        request.DaysOfWeek,
                        request.DayOfMonth,
                        request.IntervalValue,
                        intervalUnitName,
                        request.TimeOfDay,
                        DateTime.Now);

                await _repo.UpdateAsync(
                    id,
                    request.EnvironmentId,
                    request.RecurrenceType,
                    request.DaysOfWeek,
                    request.DayOfMonth,
                    request.IntervalValue,
                    request.IntervalUnitId,
                    request.TimeOfDay,
                    request.Browser,
                    request.EndDate,
                    request.Notes,
                    request.NotifyOnFailure,
                    request.NotifyOnCompletion,
                    request.NotifyOnStart,
                    nextRunDate,
                    modifiedBy);

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error updating execution schedule {ExecutionScheduleId}",
                    id);

                return StatusCode(
                    500,
                    "An unexpected error occurred while updating the execution schedule.");
            }
        }

        [HttpGet("interval-units")]
        public async Task<IActionResult> GetIntervalUnits()
        {
            try
            {
                var intervalUnits =
                    await _repo.GetIntervalUnitsAsync();

                return Ok(intervalUnits);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error retrieving interval units.");

                return StatusCode(
                    500,
                    "An unexpected error occurred while " +
                    "retrieving interval units.");
            }
        }

        private async Task<string?> ValidateRecurrenceAsync(
            RecurringScheduleRequest request)
        {
            if (request == null)
            {
                return "Request body is required.";
            }

            var validRecurrenceTypes = new[]
            {
                "Daily",
                "Weekly",
                "Monthly",
                "Interval"
            };

            if (
                string.IsNullOrWhiteSpace(
                    request.RecurrenceType) ||
                !validRecurrenceTypes.Contains(
                    request.RecurrenceType,
                    StringComparer.OrdinalIgnoreCase)
            )
            {
                return
                    "RecurrenceType must be Daily, Weekly, " +
                    "Monthly, or Interval.";
            }

            if (
                request.RecurrenceType.Equals(
                    "Weekly",
                    StringComparison.OrdinalIgnoreCase) &&
                string.IsNullOrWhiteSpace(
                    request.DaysOfWeek)
            )
            {
                return
                    "DaysOfWeek is required for a Weekly schedule.";
            }

            if (
                request.RecurrenceType.Equals(
                    "Monthly",
                    StringComparison.OrdinalIgnoreCase) &&
                request.DayOfMonth is null or < 1 or > 31
            )
            {
                return
                    "DayOfMonth must be between 1 and 31 " +
                    "for a Monthly schedule.";
            }

            if (
                request.RecurrenceType.Equals(
                    "Interval",
                    StringComparison.OrdinalIgnoreCase)
            )
            {
                if (
                    request.IntervalValue is null or < 1
                )
                {
                    return
                        "IntervalValue must be greater than zero " +
                        "for an Interval schedule.";
                }

                if (
                    request.IntervalUnitId is null or <= 0
                )
                {
                    return
                        "IntervalUnitId is required for an " +
                        "Interval schedule.";
                }

                var intervalUnitExists =
                    await _repo.IntervalUnitExistsAsync(
                        request.IntervalUnitId.Value);

                if (!intervalUnitExists)
                {
                    return
                        "The selected IntervalUnitId is invalid " +
                        "or inactive.";
                }
            }

            if (
                string.IsNullOrWhiteSpace(
                    request.Browser)
            )
            {
                return "Browser is required.";
            }

            return null;
        }

        [HttpPost("{id:int}/pause")]
        public async Task<IActionResult> Pause(int id)
        {
            var existing = await _repo.CheckExecutionScheduleExistsById(id);

            await _repo.SetActiveAsync(id, false);

            return Ok();
        }

        [HttpPost("{id:int}/resume")]
        public async Task<IActionResult> Resume(int id)
        {
            var existing = await _repo.CheckExecutionScheduleExistsById(id);

            await _repo.SetActiveAsync(id, true);

            return Ok();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var existing = await _repo.CheckExecutionScheduleExistsById(id);

            await _repo.DeleteAsync(id);

            return Ok();
        }

        [HttpGet("{id:int}/history")]
        public async Task<IActionResult> GetHistory(int id)
        {
            var history = await _repo.GetRunHistoryAsync(id);
            return Ok(history);
        }

        [HttpGet("targets")]
        public async Task<IActionResult> GetTargets(
            int executionType)
        {
            var targets =
                await _repo.GetTargetsAsync(executionType);

            return Ok(targets);
        }

        [HttpGet("filter-options")]
        public async Task<IActionResult> GetFilterOptions()
        {
            var result =
                await _repo.GetFilterOptionsAsync();

            return Ok(result);
        }
    }
}
