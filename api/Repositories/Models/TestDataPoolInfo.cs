namespace AutomationAPI.Repositories.Models
{
    public class TestDataPoolInfo
    {
        public int TestDataPoolId { get; set; }

        public string PoolCode { get; set; } = "";

        public string RecordKeyField { get; set; } = "";
    }

    public class TestDataPoolImportResult
    {
        public int TestDataPoolId { get; set; }

        public int TotalRecords { get; set; }

        public int ImportedRecords { get; set; }

        public int SkippedRecords { get; set; }
    }
}