namespace AutomationAPI.Repositories.Models
{
    public class AuthResponse
    {
        public int StatusCode { get; set; }
        public string Message { get; set; }
        public Users User { get; set; }
        public string Token { get; set; }
    }

}
