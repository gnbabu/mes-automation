using Microsoft.Data.SqlClient;
using Polly;
using Polly.Retry;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Common
{
    public static class DatabaseRetryPolicies
    {
        public static AsyncRetryPolicy CreateDefault(int retryCount = 5, int baseDelayMs = 200)
        {
            return Policy
                .Handle<SqlException>(IsTransient)
                .Or<TimeoutException>()
                .Or<System.Data.DataException>()
                .WaitAndRetryAsync(
                    retryCount,
                    attempt => TimeSpan.FromMilliseconds(Math.Pow(2, attempt) * baseDelayMs)
                );
        }

        public static bool IsTransient(SqlException ex)
        {
           return ex.Errors.Cast<SqlError>().Any(e => e.Number is
                        -2 or 53 or 1205 or 4060 or 11001 or 10928 or 10929 or 10048 or 10060 or 10061 or 10065 or 10048 or 17142);

        }
    }
}
