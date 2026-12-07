using System.Security.Claims;

namespace OrderFlow.Api.Auth;

public static class ClaimsExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? throw new InvalidOperationException("Authenticated principal has no NameIdentifier claim."));

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole(Domain.Roles.Admin);
}
