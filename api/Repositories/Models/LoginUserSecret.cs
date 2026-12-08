using System.Text.Json.Serialization;

namespace AutomationAPI.Repositories.Models
{
    public sealed class LoginUserSecret
    {
        [JsonPropertyName("password")]
        public string Password { get; set; } =
            string.Empty;

        [JsonPropertyName("totpSecret")]
        public string? TotpSecret { get; set; }
    }
}