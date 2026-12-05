#nullable enable
using System;
using System.Data;
using Dapper;

namespace Shared.Helpers
{
    public static class DapperParamExtensions
    {
        /// <summary>
        /// Universal helper: adds a parameter; if value is null and you WANT to pass NULL explicitly,
        /// it will add DBNull.Value. For XML types, you should prefer AddXmlOrSkip to avoid DBNull.
        /// </summary>
        public static void AddDb(this DynamicParameters p, string name, object? value, DbType? dbType = null)
        {
            if (dbType.HasValue)
                p.Add(name, value ?? (object)DBNull.Value, dbType: dbType.Value);
            else
                p.Add(name, value ?? (object)DBNull.Value);
        }

        /// <summary>
        /// XML helper: if xml is null, DO NOT ADD the parameter (let SQL default = NULL).
        /// If xml has a value, pass the string; SQL Server will bind it to the XML proc parameter.
        /// </summary>
        public static void AddXmlOrSkip(this DynamicParameters p, string name, string? xml)
        {
            if (xml == null)
                return; // critical: skip adding -> server uses default NULL
            p.Add(name, xml); // no DBNull.Value for XML
        }

        /// <summary>
        /// Optional helper: only add if value != null (useful for COALESCE-style updates).
        /// </summary>
        public static void AddIfNotNull(this DynamicParameters p, string name, object? value, DbType? dbType = null)
        {
            if (value == null) return;
            if (dbType.HasValue)
                p.Add(name, value, dbType: dbType.Value);
            else
                p.Add(name, value);
        }
    }
}