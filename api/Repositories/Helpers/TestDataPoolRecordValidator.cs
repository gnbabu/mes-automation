using AutomationAPI.Repositories.Models;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AutomationAPI.Repositories.Helpers
{
    public static class TestDataPoolRecordValidator
    {
        public static string Validate(
            string dataJson,
            IReadOnlyList<TestDataFieldSchema> fields,
            string recordKeyField)
        {
            JsonObject document;

            try
            {
                document = JsonNode.Parse(dataJson) as JsonObject
                    ?? throw new TestDataValidationException(
                        "DataJson must be a JSON object.");
            }
            catch (JsonException ex)
            {
                throw new TestDataValidationException(
                    $"Invalid JSON: {ex.Message}");
            }

            var fieldMap = fields
                .ToDictionary(
                    f => f.PoolFieldName ?? f.Name,
                    f => f,
                    StringComparer.OrdinalIgnoreCase);

            foreach (var property in document)
            {
                if (!fieldMap.ContainsKey(property.Key))
                {
                    throw new TestDataValidationException(
                        $"Unknown pool field '{property.Key}'.");
                }
            }

            foreach (var field in fieldMap)
            {
                if (!document.TryGetPropertyValue(
                    field.Key,
                    out var value))
                {
                    throw new TestDataValidationException(
                        $"Missing pool field '{field.Key}'.");
                }

                var text = value?.ToString() ?? "";

                if (string.IsNullOrWhiteSpace(text))
                {
                    if (!field.Value.Nullable)
                    {
                        throw new TestDataValidationException(
                            $"Field '{field.Key}' is required.");
                    }

                    continue;
                }

                switch (field.Value.Type)
                {
                    case "date":
                        if (!DateTime.TryParseExact(
                            text,
                            "yyyy-MM-dd",
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out _))
                        {
                            throw new TestDataValidationException(
                                $"Field '{field.Key}' must use yyyy-MM-dd.");
                        }
                        break;

                    case "integer":
                        if (!long.TryParse(
                            text,
                            NumberStyles.Integer,
                            CultureInfo.InvariantCulture,
                            out var number) ||
                            (field.Value.Min.HasValue &&
                             number < field.Value.Min.Value) ||
                            (field.Value.Max.HasValue &&
                             number > field.Value.Max.Value))
                        {
                            throw new TestDataValidationException(
                                $"Invalid integer for '{field.Key}'.");
                        }
                        break;

                    case "decimal":
                        if (!decimal.TryParse(
                            text,
                            NumberStyles.Number,
                            CultureInfo.InvariantCulture,
                            out _))
                        {
                            throw new TestDataValidationException(
                                $"Invalid decimal for '{field.Key}'.");
                        }
                        break;

                    case "boolean":
                        if (!bool.TryParse(text, out _) &&
                            text != "1" &&
                            text != "0")
                        {
                            throw new TestDataValidationException(
                                $"Invalid boolean for '{field.Key}'.");
                        }
                        break;

                    case "enum":
                        if (field.Value.Options == null ||
                            !field.Value.Options.Contains(
                                text,
                                StringComparer.OrdinalIgnoreCase))
                        {
                            throw new TestDataValidationException(
                                $"Invalid option for '{field.Key}'.");
                        }
                        break;
                }
            }

            if (string.IsNullOrWhiteSpace(recordKeyField) ||
                !fieldMap.ContainsKey(recordKeyField) ||
                !document.TryGetPropertyValue(
                    recordKeyField,
                    out var keyValue) ||
                string.IsNullOrWhiteSpace(keyValue?.ToString()))
            {
                throw new TestDataValidationException(
                    $"Record key '{recordKeyField}' is required.");
            }

            return keyValue!.ToString().Trim();
        }
    }
}