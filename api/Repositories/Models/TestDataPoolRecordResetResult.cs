namespace AutomationAPI.Repositories.Models
{
    public class TestDataPoolRecordResetResult
    {
        public int TestDataPoolId { get; set; }

        public long? TestDataPoolRecordId { get; set; }

        public int TotalRecords { get; set; }

        public int ResetRecords { get; set; }

        public int SkippedRecords { get; set; }
    }
}