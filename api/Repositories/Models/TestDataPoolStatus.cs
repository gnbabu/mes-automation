namespace AutomationAPI.Repositories.Models
{
    public class TestDataPoolStatus
    {
        public int TestDataPoolId { get; set; }

        public int EnvironmentId { get; set; }

        public string PoolCode { get; set; } = "";

        public string PoolName { get; set; } = "";

        public string PoolType { get; set; } = "";

        public string RecordKeyField { get; set; } = "";

        public int TotalRecords { get; set; }

        public int AvailableRecords { get; set; }

        public int ReservedRecords { get; set; }

        public int ConsumedRecords { get; set; }

        public int ReviewRequiredRecords { get; set; }
    }
}