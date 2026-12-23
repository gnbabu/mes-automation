namespace AutomationAPI.Repositories.Models
{
    public class TestDataPoolRecord
    {
        public long TestDataPoolRecordId { get; set; }

        public int TestDataPoolId { get; set; }

        public string RecordKey { get; set; } = "";

        public string DataJson { get; set; } = "{}";

        public string Status { get; set; } = "";

        public bool IsActive { get; set; }

        public DateTime CreatedOn { get; set; }

        public DateTime? LastModifiedOn { get; set; }
    }

    public class TestDataPoolRecordPagedResult
    {
        public int TotalRecords { get; set; }

        public int PageNumber { get; set; }

        public int PageSize { get; set; }

        public List<TestDataPoolRecord> Records { get; set; } = new();
    }

    public class TestDataPoolRecordSaveRequest
    {
        public int TestCaseAssignmentId { get; set; }

        public string DataJson { get; set; } = "{}";
    }

    public class TestDataPoolRecordDeleteResult
    {
        public long TestDataPoolRecordId { get; set; }

        public bool IsDeleted { get; set; }
    }
}
