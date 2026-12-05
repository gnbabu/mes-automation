namespace AutomationAPI.Repositories
{
    // Keeps recurrence date calculations isolated from the
    // controller, repository, and worker processing logic.
    //
    // Scheduling currently uses local server time throughout
    // the existing pipeline, so this calculator continues to
    // use DateTime.Now/local DateTime values.
    public static class RecurrenceCalculator
    {
        public static DateTime ComputeNextRunDate(
            string recurrenceType,
            string? daysOfWeek,
            int? dayOfMonth,
            int? intervalValue,
            string? intervalUnitName,
            TimeSpan timeOfDay,
            DateTime after)
        {
            if (string.IsNullOrWhiteSpace(recurrenceType))
            {
                throw new ArgumentException(
                    "RecurrenceType is required.",
                    nameof(recurrenceType));
            }

            return recurrenceType.Trim().ToUpperInvariant() switch
            {
                "DAILY" =>
                    NextDaily(
                        timeOfDay,
                        after),

                "WEEKLY" =>
                    NextWeekly(
                        daysOfWeek,
                        timeOfDay,
                        after),

                "MONTHLY" =>
                    NextMonthly(
                        dayOfMonth ??
                        throw new ArgumentException(
                            "DayOfMonth is required for a Monthly schedule.",
                            nameof(dayOfMonth)),
                        timeOfDay,
                        after),

                "INTERVAL" =>
                    NextInterval(
                        intervalValue ??
                        throw new ArgumentException(
                            "IntervalValue is required for an Interval schedule.",
                            nameof(intervalValue)),
                        intervalUnitName ??
                        throw new ArgumentException(
                            "IntervalUnitName is required for an Interval schedule.",
                            nameof(intervalUnitName)),
                        timeOfDay,
                        after),

                _ =>
                    throw new ArgumentException(
                        $"Unknown RecurrenceType '{recurrenceType}'.",
                        nameof(recurrenceType))
            };
        }

        private static DateTime NextDaily(
            TimeSpan timeOfDay,
            DateTime after)
        {
            var candidate =
                after.Date + timeOfDay;

            return candidate > after
                ? candidate
                : candidate.AddDays(1);
        }

        private static DateTime NextWeekly(
            string? daysOfWeek,
            TimeSpan timeOfDay,
            DateTime after)
        {
            var days =
                ParseDaysOfWeek(daysOfWeek);

            if (days.Count == 0)
            {
                throw new ArgumentException(
                    "At least one valid day is required for a Weekly schedule.",
                    nameof(daysOfWeek));
            }

            /*
             * Include today as a possible occurrence.
             * The candidate must still be later than 'after'.
             */
            for (var offset = 0; offset <= 7; offset++)
            {
                var candidateDate =
                    after.Date.AddDays(offset);

                if (
                    !days.Contains(
                        (int)candidateDate.DayOfWeek)
                )
                {
                    continue;
                }

                var candidate =
                    candidateDate + timeOfDay;

                if (candidate > after)
                {
                    return candidate;
                }
            }

            throw new InvalidOperationException(
                "Unable to calculate the next Weekly occurrence.");
        }

        private static DateTime NextMonthly(
            int dayOfMonth,
            TimeSpan timeOfDay,
            DateTime after)
        {
            if (
                dayOfMonth < 1 ||
                dayOfMonth > 31
            )
            {
                throw new ArgumentOutOfRangeException(
                    nameof(dayOfMonth),
                    "DayOfMonth must be between 1 and 31.");
            }

            var candidate =
                BuildMonthlyDate(
                    after.Year,
                    after.Month,
                    dayOfMonth,
                    timeOfDay);

            if (candidate > after)
            {
                return candidate;
            }

            var nextMonth =
                NextMonth(
                    after.Year,
                    after.Month);

            return BuildMonthlyDate(
                nextMonth.Year,
                nextMonth.Month,
                dayOfMonth,
                timeOfDay);
        }

        private static DateTime NextInterval(
            int intervalValue,
            string intervalUnitName,
            TimeSpan startTime,
            DateTime after)
        {
            if (intervalValue <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(intervalValue),
                    "IntervalValue must be greater than zero.");
            }

            if (string.IsNullOrWhiteSpace(intervalUnitName))
            {
                throw new ArgumentException(
                    "IntervalUnitName is required.",
                    nameof(intervalUnitName));
            }

            var interval =
                intervalUnitName.Trim().ToUpperInvariant() switch
                {
                    "MINUTE" or "MINUTES" =>
                        TimeSpan.FromMinutes(
                            intervalValue),

                    "HOUR" or "HOURS" =>
                        TimeSpan.FromHours(
                            intervalValue),

                    _ =>
                        throw new ArgumentException(
                            $"Unsupported interval unit '{intervalUnitName}'.",
                            nameof(intervalUnitName))
                };

            /*
             * The time entered on the page represents the
             * first occurrence for the interval schedule.
             */
            var firstOccurrence =
                after.Date + startTime;

            /*
             * If today's start time is still in the future,
             * it is the next occurrence.
             */
            if (firstOccurrence > after)
            {
                return firstOccurrence;
            }

            /*
             * Today's start time has already passed.
             * Calculate the first interval boundary strictly
             * later than 'after'.
             *
             * Example:
             *
             * Start:    1:00 PM
             * Interval: 5 minutes
             * After:    1:07 PM
             * Result:   1:10 PM
             */
            var elapsed =
                after - firstOccurrence;

            var completedIntervals =
                (long)Math.Floor(
                    elapsed.Ticks /
                    (double)interval.Ticks);

            return firstOccurrence.AddTicks(
                checked(
                    (completedIntervals + 1) *
                    interval.Ticks));
        }

        // If the configured day does not exist in the target
        // month, use that month's final day.
        //
        // Example:
        // DayOfMonth 31 in February becomes February 28 or 29.
        private static DateTime BuildMonthlyDate(
            int year,
            int month,
            int dayOfMonth,
            TimeSpan timeOfDay)
        {
            var clampedDay =
                Math.Min(
                    dayOfMonth,
                    DateTime.DaysInMonth(
                        year,
                        month));

            return new DateTime(
                year,
                month,
                clampedDay) + timeOfDay;
        }

        private static (
            int Year,
            int Month
        ) NextMonth(
            int year,
            int month)
        {
            return month == 12
                ? (year + 1, 1)
                : (year, month + 1);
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
                var part in daysOfWeek.Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries)
            )
            {
                if (
                    int.TryParse(
                        part,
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