using System.Security.Claims;
using MotoGrid.Common.Constants;

namespace MotoGrid.Web.Infrastructure;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Id of the logged-in user (from the authentication cookie).</summary>
    public static string GetUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The user is not logged in.");

    /// <summary>Id of the logged-in user, or null for a guest.</summary>
    public static string? GetUserIdOrNull(this ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true ? user.FindFirstValue(ClaimTypes.NameIdentifier) : null;

    /// <summary>The display name from the login cookie, or the user name if it is missing.</summary>
    public static string GetDisplayName(this ClaimsPrincipal user) =>
        user.FindFirstValue(ApplicationClaimsPrincipalFactory.DisplayNameClaim) ?? user.Identity?.Name ?? string.Empty;

    /// <summary>True for moderators and administrators.</summary>
    public static bool CanModerate(this ClaimsPrincipal user) =>
        user.IsInRole(RoleConstants.Administrator) || user.IsInRole(RoleConstants.Moderator);
}
