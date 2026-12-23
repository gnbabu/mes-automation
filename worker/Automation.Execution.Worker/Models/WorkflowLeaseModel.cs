namespace Automation.Execution.Worker.Models
{
    public class WorkflowLeaseModel
    {
        public Guid WorkflowLeaseToken { get; set; }

        public DateTime WorkflowLeaseExpiresDateTime { get; set; }
    }
}