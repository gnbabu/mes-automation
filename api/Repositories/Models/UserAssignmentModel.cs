namespace AutomationAPI.Repositories.Models
{
    public class UserAssignmentModel
    {
        public Guid UserId { get; set; }

        public string UserName { get; set; } =
            string.Empty;
    }
}