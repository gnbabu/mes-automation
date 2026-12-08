public class ReleaseExecutionInfoModel
{
    public int ReleaseId { get; set; }

    public int EnvironmentId { get; set; }

    public string ReleaseLifecycle { get; set; }
        = string.Empty;
}