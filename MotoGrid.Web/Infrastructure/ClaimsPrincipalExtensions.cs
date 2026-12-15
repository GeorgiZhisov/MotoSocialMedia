using System.Security.Claims;

namespace MotoGrid.Web.Infrastructure;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Id of the logged-in user (from the authentication cookie).</summary>
    public static string GetUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The user is not logged in.");
}
