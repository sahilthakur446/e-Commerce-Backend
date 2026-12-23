using eCommerce.Utilities.Exceptions;
using System.Security.Claims;

namespace e_Commerce.API.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        public static int GetUserId(this ClaimsPrincipal user)
        {
            var claim = user.FindFirst("userid")?.Value
                ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(claim, out var userId) || userId <= 0)
            {
                throw new UnauthorizedException("Invalid or missing user identifier in token.");
            }

            return userId;
        }

        public static bool IsAdmin(this ClaimsPrincipal user)
        {
            return user.IsInRole("Admin");
        }

        public static void EnsureOwnerOrAdmin(this ClaimsPrincipal user, int targetUserId)
        {
            if (user.IsAdmin())
            {
                return;
            }

            var currentUserId = user.GetUserId();
            if (currentUserId != targetUserId)
            {
                throw new ForbiddenException("You do not have permission to access this resource.");
            }
        }
    }
}
