using System.Security.Claims;

namespace AradhyaMotor.Api.Infrastructure;

public static class ClaimsExtensions
{
    public const string SecurityStampClaim = "am:stamp";

    public static int? GetAdminId(this ClaimsPrincipal user)
        => int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
