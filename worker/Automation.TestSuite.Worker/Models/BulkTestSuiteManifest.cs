namespace Automation.TestSuite.Worker.Models
{
    public class BulkTestSuiteManifest
    {
        public Guid UserGuid { get; set; }
        public List<BulkTestSuitePackage> Packages { get; set; } = new();
    }

    public class BulkTestSuitePackage
    {
        public string FileName { get; set; } = string.Empty;

        public string TestSuiteName { get; set; } = string.Empty;

        public string Version { get; set; } = string.Empty;

        public string ReleaseNotes { get; set; } = string.Empty;
    }
}