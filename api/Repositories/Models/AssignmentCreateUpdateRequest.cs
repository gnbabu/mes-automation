using AutomationAPI.Repositories.Models;

public class AssignmentCreateUpdateRequest
{
    public int ReleaseId { get; set; }

    public Guid AssignedUser { get; set; }

    public Guid AssignedBy { get; set; }

    public string AssignmentStatus { get; set; } =
        string.Empty;

    public string? AssignmentBehavior { get; set; }

    public string ReleaseName { get; set; } =
        string.Empty;

    public string Environment { get; set; } =
        string.Empty;

    public IEnumerable<TestCaseRequestModel> TestCases { get; set; } = Enumerable.Empty<TestCaseRequestModel>();
}