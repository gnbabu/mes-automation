using AutomationAPI.Repositories.Models;
using System.Xml;

namespace AutomationAPI.Repositories.TestRunner
{
    public static class RequiredLoginDiscoveryService
    {
        public static List<string> Discover(
            RequiredLoginMetadataModel metadata)
        {
            if (metadata == null)
                throw new ArgumentNullException(nameof(metadata));

            if (string.IsNullOrWhiteSpace(metadata.ActiveLocationPath))
                throw new InvalidOperationException(
                    "TestSuite ActiveLocationPath is missing.");

            if (string.IsNullOrWhiteSpace(metadata.EntryAssembly))
                throw new InvalidOperationException(
                    "TestSuite EntryAssembly is missing.");

            if (string.IsNullOrWhiteSpace(metadata.EntryClass) ||
                string.IsNullOrWhiteSpace(metadata.EntryMethod))
                throw new InvalidOperationException(
                    "TestCase EntryClass or EntryMethod is missing.");

            var assemblyName = Path.GetFileName(
                metadata.EntryAssembly.Trim());

            if (!assemblyName.EndsWith(
                    ".dll",
                    StringComparison.OrdinalIgnoreCase))
            {
                assemblyName += ".dll";
            }

            var dllPath = Path.Combine(
                metadata.ActiveLocationPath,
                assemblyName);

            if (!File.Exists(dllPath))
                throw new FileNotFoundException(
                    "TestSuite assembly was not found.",
                    dllPath);

            var exploreXml = NUnitEngineHelper.Explore(dllPath);

            var matchingTestCases =
                NUnitEngineHelper.FindMatchingTestCases(
                    exploreXml,
                    metadata.EntryClass,
                    metadata.EntryMethod);

            if (matchingTestCases.Count == 0)
                throw new InvalidOperationException(
                    $"Test method '{metadata.EntryClass}." +
                    $"{metadata.EntryMethod}' was not found.");

            var aliases = new List<string>();

            var testCaseNodes =
                exploreXml.SelectNodes("//test-case");

            if (testCaseNodes == null)
                return aliases;

            foreach (XmlNode testCaseNode in testCaseNodes)
            {
                var fullClassName =
                    testCaseNode.Attributes?["classname"]?.Value ?? "";

                var simpleClassName =
                    fullClassName.Split('.').LastOrDefault() ?? "";

                var methodName =
                    testCaseNode.Attributes?["methodname"]?.Value ?? "";

                var classMatches =
                    fullClassName.Equals(
                        metadata.EntryClass,
                        StringComparison.OrdinalIgnoreCase)
                    ||
                    simpleClassName.Equals(
                        metadata.EntryClass,
                        StringComparison.OrdinalIgnoreCase);

                var methodMatches =
                    methodName.Equals(
                        metadata.EntryMethod,
                        StringComparison.OrdinalIgnoreCase);

                if (!classMatches || !methodMatches)
                    continue;

                aliases.AddRange(
                    ExploreXmlParser.GetProperties(
                        testCaseNode,
                        "RequiredLogin"));
            }

            return aliases
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}