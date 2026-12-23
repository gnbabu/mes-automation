using AutomationAPI.Repositories.Models;
using Microsoft.VisualBasic.FileIO;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace AutomationAPI.Repositories.Helpers
{
    public static class TestDataPoolCsvParser
    {
        public static string Parse(
            Stream csvStream,
            IReadOnlyList<TestDataFieldSchema> poolFields,
            string recordKeyField)
        {
            ArgumentNullException.ThrowIfNull(csvStream);
            ArgumentNullException.ThrowIfNull(poolFields);

            if (string.IsNullOrWhiteSpace(recordKeyField))
            {
                throw new ArgumentException(
                    "RecordKeyField is required.",
                    nameof(recordKeyField));
            }

            var fields = poolFields
                .Where(f => !string.IsNullOrWhiteSpace(f.PoolFieldName))
                .ToDictionary(
                    f => f.PoolFieldName!,
                    f => f,
                    StringComparer.OrdinalIgnoreCase);

            if (!fields.ContainsKey(recordKeyField))
            {
                throw new TestDataValidationException(
                    $"Record key field '{recordKeyField}' " +
                    "is not defined in the reflected pool.");
            }

            var records = new Dictionary<
                string,
                Dictionary<string, object?>>(
                    StringComparer.OrdinalIgnoreCase);

            using var reader = new StreamReader(
                csvStream,
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: true,
                leaveOpen: true);

            using var parser = new TextFieldParser(reader);

            parser.TextFieldType = FieldType.Delimited;
            parser.SetDelimiters(",");
            parser.HasFieldsEnclosedInQuotes = true;
            parser.TrimWhiteSpace = true;

            if (parser.EndOfData)
            {
                throw new TestDataValidationException(
                    "The CSV file is empty.");
            }

            var headers = parser.ReadFields();

            if (headers == null ||
                headers.Length != 3 ||
                !headers[0].Equals("RecordId",
                    StringComparison.OrdinalIgnoreCase) ||
                !headers[1].Equals("Key",
                    StringComparison.OrdinalIgnoreCase) ||
                !headers[2].Equals("Value",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new TestDataValidationException(
                    "CSV headers must be RecordId,Key,Value.");
            }

            var lineNumber = 1;

            while (!parser.EndOfData)
            {
                string[]? values;

                try
                {
                    values = parser.ReadFields();
                }
                catch (MalformedLineException ex)
                {
                    throw new TestDataValidationException(
                        $"Invalid CSV at line {ex.LineNumber}: " +
                        ex.Message);
                }

                lineNumber++;

                if (values == null || values.Length != 3)
                {
                    throw new TestDataValidationException(
                        $"Invalid CSV row at line {lineNumber}.");
                }

                var recordId = values[0].Trim();
                var key = values[1].Trim();
                var value = values[2].Trim();

                if (string.IsNullOrWhiteSpace(recordId) ||
                    string.IsNullOrWhiteSpace(key))
                {
                    throw new TestDataValidationException(
                        $"RecordId and Key are required at line {lineNumber}.");
                }

                if (!fields.TryGetValue(key, out var field))
                {
                    throw new TestDataValidationException(
                        $"Unknown pool field '{key}' at line {lineNumber}.");
                }

                if (!records.TryGetValue(recordId, out var record))
                {
                    record = new Dictionary<string, object?>(
                        StringComparer.OrdinalIgnoreCase);

                    records.Add(recordId, record);
                }

                var fieldName = field.PoolFieldName!;

                if (record.ContainsKey(fieldName))
                {
                    throw new TestDataValidationException(
                        $"Duplicate field '{fieldName}' " +
                        $"in RecordId '{recordId}'.");
                }

                record.Add(
                    fieldName,
                    ConvertValue(field, value, lineNumber));
            }

            if (records.Count == 0)
            {
                throw new TestDataValidationException(
                    "The CSV contains no records.");
            }

            var result = new List<object>();
            var recordKeys = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

            foreach (var (recordId, record) in records)
            {
                foreach (var field in fields.Values)
                {
                    if (!record.ContainsKey(field.PoolFieldName!))
                    {
                        throw new TestDataValidationException(
                            $"RecordId '{recordId}' is missing " +
                            $"field '{field.PoolFieldName}'.");
                    }
                }

                var recordKey = Convert.ToString(
                    record[recordKeyField],
                    CultureInfo.InvariantCulture);

                if (string.IsNullOrWhiteSpace(recordKey))
                {
                    throw new TestDataValidationException(
                        $"RecordId '{recordId}' has an empty record key.");
                }

                if (!recordKeys.Add(recordKey))
                {
                    throw new TestDataValidationException(
                        $"Duplicate business record key '{recordKey}'.");
                }

                result.Add(new
                {
                    RecordKey = recordKey,
                    Data = record
                });
            }

            return JsonSerializer.Serialize(result);
        }

        private static object? ConvertValue(
            TestDataFieldSchema field,
            string value,
            int lineNumber)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                if (field.Nullable)
                    return null;

                throw new TestDataValidationException(
                    $"Field '{field.PoolFieldName}' " +
                    $"cannot be empty at line {lineNumber}.");
            }

            switch (field.Type)
            {
                case "date":
                    if (!DateTime.TryParseExact(
                        value,
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out var date))
                    {
                        throw new TestDataValidationException(
                            $"Invalid date for '{field.PoolFieldName}' " +
                            $"at line {lineNumber}. Expected yyyy-MM-dd.");
                    }

                    return date.ToString(
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture);

                case "integer":
                    if (!long.TryParse(
                        value,
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out var number) ||
                        (field.Min.HasValue && number < field.Min.Value) ||
                        (field.Max.HasValue && number > field.Max.Value))
                    {
                        throw new TestDataValidationException(
                            $"Invalid integer for '{field.PoolFieldName}' " +
                            $"at line {lineNumber}.");
                    }

                    return number;

                case "decimal":
                    if (!decimal.TryParse(
                        value,
                        NumberStyles.Number,
                        CultureInfo.InvariantCulture,
                        out var decimalValue))
                    {
                        throw new TestDataValidationException(
                            $"Invalid decimal for '{field.PoolFieldName}' " +
                            $"at line {lineNumber}.");
                    }

                    return decimalValue;

                case "boolean":
                    if (value.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                        value.Equals("yes", StringComparison.OrdinalIgnoreCase) ||
                        value == "1")
                        return true;

                    if (value.Equals("false", StringComparison.OrdinalIgnoreCase) ||
                        value.Equals("no", StringComparison.OrdinalIgnoreCase) ||
                        value == "0")
                        return false;

                    throw new TestDataValidationException(
                        $"Invalid boolean for '{field.PoolFieldName}' " +
                        $"at line {lineNumber}.");

                case "enum":
                    var option = field.Options?.FirstOrDefault(
                        x => x.Equals(
                            value,
                            StringComparison.OrdinalIgnoreCase));

                    if (option == null)
                    {
                        throw new TestDataValidationException(
                            $"Invalid option for '{field.PoolFieldName}' " +
                            $"at line {lineNumber}.");
                    }

                    return option;

                default:
                    return value;
            }
        }
    }
}