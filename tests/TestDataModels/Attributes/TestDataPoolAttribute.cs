using System;

namespace TestDataModels
{
    [AttributeUsage(
        AttributeTargets.Property,
        AllowMultiple = false,
        Inherited = true)]
    public sealed class TestDataPoolAttribute : Attribute
    {
        public string PoolCode { get; }

        public string FieldName { get; }

        public TestDataPoolAttribute(
            string poolCode,
            string fieldName)
        {
            if (string.IsNullOrWhiteSpace(poolCode))
            {
                throw new ArgumentException(
                    "Pool code is required.",
                    nameof(poolCode));
            }

            if (string.IsNullOrWhiteSpace(fieldName))
            {
                throw new ArgumentException(
                    "Field name is required.",
                    nameof(fieldName));
            }

            PoolCode = poolCode;
            FieldName = fieldName;
        }
    }
}