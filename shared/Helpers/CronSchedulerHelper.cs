using Cronos;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Helpers
{
    public static class CronSchedulerHelper
    {
        public static (bool IsValid, string? Error, bool HasSeconds) ValidateCron(string expr)
        {
            if (string.IsNullOrWhiteSpace(expr))
                return (false, "Expression is empty.", false);

            var parts = expr.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length is not (5 or 6))
                return (false, $"Unexpected field count: {parts.Length}. Expected 5 (no seconds) or 6 (with seconds).", false);

            try
            {
                _ = CronExpression.Parse(expr, parts.Length == 6 ? CronFormat.IncludeSeconds : CronFormat.Standard);
                return (true, null, parts.Length == 6);
            }
            catch (Exception ex)
            {
                return (false, $"Invalid cron: {ex.Message}", parts.Length == 6);
            }
        }
    }
}
