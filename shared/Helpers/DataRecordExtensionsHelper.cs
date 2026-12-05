using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace Shared.Helpers
{
    public static class DataRecordExtensions
    {
        public static DateTime? GetDateTimeNullable(this System.Data.IDataRecord r, string name)
        {
            var i = r.GetOrdinal(name);
            return r.IsDBNull(i) ? (DateTime?)null : r.GetDateTime(i);
        }

        public static int? GetInt32Nullable(this System.Data.IDataRecord r, string name)
        {
            var i = r.GetOrdinal(name);
            return r.IsDBNull(i) ? (int?)null : r.GetInt32(i);
        }

        public static string? GetStringNullable(this IDataRecord r, string name)
        {
            var i = r.GetOrdinal(name);
            return r.IsDBNull(i) ? null : r.GetString(i);
        }
    }
}
