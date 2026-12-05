using System.Security.Claims;

namespace AutomationAPI.Helpers
{
    public static class ClaimsPrincipalExtensions
    {
        public static Guid GetUserGuid(
            this ClaimsPrincipal user)
        {
            var value =
                user.FindFirst("UserGuid")?.Value;

            if (string.IsNullOrWhiteSpace(value))
            {
                throw new UnauthorizedAccessException(
                    "UserGuid claim not found.");
            }

            return Guid.Parse(value);
        }
    }
}