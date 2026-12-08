namespace AutomationAPI.Repositories.Models
{
    public sealed class ResolvedLoginAliasModel
    {
        public int LoginUserId { get; set; }

        public string UserName { get; set; } = string.Empty;

        public int AuthenticationTypeId { get; set; }
    }
}