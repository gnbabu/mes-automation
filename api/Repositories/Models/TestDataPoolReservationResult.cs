namespace AutomationAPI.Repositories.Models
{
    public class TestDataPoolReservationResult
    {
        public long TestDataPoolReservationId { get; set; }
        public int TestDataPoolId { get; set; }
        public long TestDataPoolRecordId { get; set; }
        public int ExecutionId { get; set; }
        public int TestCaseAssignmentId { get; set; }
        public string PoolCode { get; set; } = "";
        public string PoolType { get; set; } = "";
        public string ScenarioPath { get; set; } = "";
        public string RecordKey { get; set; } = "";
        public string DataJson { get; set; } = "{}";
        public string ReservationStatus { get; set; } = "";
        public bool IsExistingReservation { get; set; }
    }
}