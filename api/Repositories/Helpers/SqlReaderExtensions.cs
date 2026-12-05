using Microsoft.Data.SqlClient;

namespace AutomationAPI.Repositories.Helpers
{
    public static class SqlReaderExtensions
    {
        public static T? GetNullable<T>(this SqlDataReader reader, string columnName) where T : struct
        {
            int ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? (T?)null : reader.GetFieldValue<T>(ordinal);
        }

        public static string? GetNullableString(this SqlDataReader reader, string columnName)
        {
            int ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
        }

        public static long? GetNullableInt64(this SqlDataReader reader, string columnName)
        {
            var ordinal =
                reader.GetOrdinal(columnName);

            if (reader.IsDBNull(ordinal))
            {
                return null;
            }

            return Convert.ToInt64(
                reader.GetValue(ordinal));
        }

        public static decimal? GetNullableDecimal(this SqlDataReader reader, string columnName)
        {
            var ordinal =
                reader.GetOrdinal(columnName);

            if (reader.IsDBNull(ordinal))
            {
                return null;
            }

            return Convert.ToDecimal(
                reader.GetValue(ordinal));
        }

        public static bool? GetNullableBool(this SqlDataReader reader, string columnName)
        {
            int ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetBoolean(ordinal);
        }

        public static long? GetNullableLong(this SqlDataReader reader, string columnName)
        {
            return reader.GetNullable<long>(columnName);
        }

        public static Guid? GetNullableGuid(this SqlDataReader reader, string columnName)
        {
            return reader.GetNullable<Guid>(columnName);
        }

        public static int? GetNullableInt(this SqlDataReader reader, string columnName)
        {
            return reader.GetNullable<int>(columnName);
        }

        public static DateTime? GetNullableDateTime(this SqlDataReader reader, string columnName)
        {
            return reader.GetNullable<DateTime>(columnName);
        }
        public static double? GetNullableDouble(this SqlDataReader reader, string column)
        {
            var ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? (double?)null : reader.GetDouble(ordinal);
        }

    }

}
