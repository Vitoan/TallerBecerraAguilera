using System.Security.Claims;

namespace TallerBecerraAguilera.Helpers
{
    public static class ClaimsPrincipalExtensions
    {
        public static bool TryGetUserId(this ClaimsPrincipal? user, out int userId)
        {
            return int.TryParse(user?.FindFirst("Id")?.Value, out userId);
        }
    }
}
