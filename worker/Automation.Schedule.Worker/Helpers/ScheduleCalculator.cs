using Automation.Schedule.Worker.Models;

namespace Automation.Schedule.Worker.Helpers
{
    public static class ScheduleCalculator
    {
        public static DateTime? GetNextRun(
            ExecutionSchedule schedule,
            DateTime scheduledRunDateTime)
        {
            DateTime? nextRun =
                ((ScheduleType)schedule.ScheduleTypeId)
                switch
                {
                    ScheduleType.OneTime =>
                        null,

                    ScheduleType.Daily =>
                        scheduledRunDateTime.AddDays(1),

                    ScheduleType.Weekly =>
                        GetNextWeeklyRun(
                            schedule,
                            scheduledRunDateTime),

                    ScheduleType.Monthly =>
                        GetNextMonthlyRun(
                            schedule,
                            scheduledRunDateTime),

                    ScheduleType.Yearly =>
                        scheduledRunDateTime.AddYears(1),

                    ScheduleType.Interval =>
                        GetNextIntervalRun(
                            schedule,
                            scheduledRunDateTime),

                    _ =>
                        throw new InvalidOperationException(
                            $"Unsupported ScheduleTypeId " +
                            $"'{schedule.ScheduleTypeId}'.")
                };

            if (
                nextRun.HasValue &&
                schedule.EndDateTime.HasValue &&
                nextRun.Value >
                schedule.EndDateTime.Value
            )
            {
                return null;
            }

            return nextRun;
        }

        private static DateTime GetNextIntervalRun(
            ExecutionSchedule schedule,
            DateTime scheduledRunDateTime)
        {
            if (
                schedule.IntervalValue is null or <= 0
            )
            {
                throw new InvalidOperationException(
                    $"ExecutionScheduleId " +
                    $"{schedule.ExecutionScheduleId} " +
                    "has an invalid IntervalValue.");
            }

            if (
                string.IsNullOrWhiteSpace(
                    schedule.IntervalUnitName)
            )
            {
                throw new InvalidOperationException(
                    $"ExecutionScheduleId " +
                    $"{schedule.ExecutionScheduleId} " +
                    "has no IntervalUnitName.");
            }

            return schedule.IntervalUnitName
                .Trim()
                .ToUpperInvariant()
                switch
            {
                "MINUTE" or "MINUTES" =>
                    scheduledRunDateTime.AddMinutes(
                        schedule.IntervalValue.Value),

                "HOUR" or "HOURS" =>
                    scheduledRunDateTime.AddHours(
                        schedule.IntervalValue.Value),

                _ =>
                    throw new InvalidOperationException(
                        $"Unsupported interval unit " +
                        $"'{schedule.IntervalUnitName}'.")
            };
        }

        private static DateTime GetNextWeeklyRun(
            ExecutionSchedule schedule,
            DateTime scheduledRunDateTime)
        {
            var selectedDays =
                ParseDaysOfWeek(
                    schedule.DaysOfWeek);

            if (selectedDays.Count == 0)
            {
                throw new InvalidOperationException(
                    $"ExecutionScheduleId " +
                    $"{schedule.ExecutionScheduleId} " +
                    "does not have any weekly days configured.");
            }

            var timeOfDay =
                schedule.TimeOfDay ??
                scheduledRunDateTime.TimeOfDay;

            /*
             * Start with the following day because the current
             * scheduled occurrence has already been processed.
             */
            for (
                var offset = 1;
                offset <= 7;
                offset++
            )
            {
                var candidateDate =
                    scheduledRunDateTime
                        .Date
                        .AddDays(offset);

                if (
                    selectedDays.Contains(
                        (int)candidateDate.DayOfWeek)
                )
                {
                    return candidateDate +
                        timeOfDay;
                }
            }

            throw new InvalidOperationException(
                $"Unable to calculate the next weekly run " +
                $"for ExecutionScheduleId " +
                $"{schedule.ExecutionScheduleId}.");
        }

        private static DateTime GetNextMonthlyRun(
            ExecutionSchedule schedule,
            DateTime scheduledRunDateTime)
        {
            if (
                schedule.DayOfMonth is null or < 1 or > 31
            )
            {
                throw new InvalidOperationException(
                    $"ExecutionScheduleId " +
                    $"{schedule.ExecutionScheduleId} " +
                    "has an invalid DayOfMonth.");
            }

            var timeOfDay =
                schedule.TimeOfDay ??
                scheduledRunDateTime.TimeOfDay;

            var nextMonth =
                new DateTime(
                    scheduledRunDateTime.Year,
                    scheduledRunDateTime.Month,
                    1)
                .AddMonths(1);

            var actualDay =
                Math.Min(
                    schedule.DayOfMonth.Value,
                    DateTime.DaysInMonth(
                        nextMonth.Year,
                        nextMonth.Month));

            return new DateTime(
                nextMonth.Year,
                nextMonth.Month,
                actualDay) + timeOfDay;
        }

        private static HashSet<int> ParseDaysOfWeek(
            string? daysOfWeek)
        {
            var result =
                new HashSet<int>();

            if (string.IsNullOrWhiteSpace(daysOfWeek))
            {
                return result;
            }

            foreach (
                var value in daysOfWeek.Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries)
            )
            {
                if (
                    int.TryParse(
                        value,
                        out var day) &&
                    day is >= 0 and <= 6
                )
                {
                    result.Add(day);
                }
            }

            return result;
        }
    }
}