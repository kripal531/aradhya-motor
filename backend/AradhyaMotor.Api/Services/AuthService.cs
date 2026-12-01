using System.Security.Claims;
using AradhyaMotor.Api.Data;
using AradhyaMotor.Api.Domain;
using AradhyaMotor.Api.Dtos;
using AradhyaMotor.Api.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AradhyaMotor.Api.Services;

public interface IAuthService
{
    Task<AdminMeDto?> SignInAsync(HttpContext http, string userName, string password, CancellationToken ct);
    Task SignOutAsync(HttpContext http);
    Task<AdminMeDto> GetMeAsync(int adminId, CancellationToken ct);
    Task ChangePasswordAsync(HttpContext http, int adminId, ChangePasswordRequest req, CancellationToken ct);
}

/// <summary>
/// Cookie-based admin authentication. Passwords are hashed with ASP.NET Core Identity's
/// PasswordHasher (PBKDF2, salted). The auth cookie is HttpOnly + SameSite=Strict.
/// </summary>
public class AuthService(AppDbContext db, IPasswordHasher<AdminUser> hasher, IActivityLogger activity, ILogger<AuthService> logger) : IAuthService
{
    public async Task<AdminMeDto?> SignInAsync(HttpContext http, string userName, string password, CancellationToken ct)
    {
        var name = userName.Trim().ToLowerInvariant();
        var user = await db.AdminUsers.FirstOrDefaultAsync(u => u.UserName.ToLower() == name || u.Email.ToLower() == name, ct);

        if (user is null || !user.IsActive)
        {
            // Spend similar time as a real check so usernames can't be probed by timing.
            hasher.VerifyHashedPassword(new AdminUser(), DummyHash, password);
            logger.LogWarning("Failed admin login for unknown/inactive user.");
            return null;
        }

        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
        {
            logger.LogWarning("Failed admin login for user {UserId}.", user.Id);
            return null;
        }
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            user.PasswordHash = hasher.HashPassword(user, password);

        user.LastLoginAt = DateTime.UtcNow;
        activity.Log(user.Id, "LoggedIn", "AdminUser", user.Id);
        await db.SaveChangesAsync(ct);

        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, BuildPrincipal(user),
            new AuthenticationProperties { IsPersistent = true });
        return new AdminMeDto(user.Id, user.UserName, user.Email, user.Role);
    }

    public Task SignOutAsync(HttpContext http) => http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

    public async Task<AdminMeDto> GetMeAsync(int adminId, CancellationToken ct)
    {
        var u = await db.AdminUsers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == adminId, ct) ?? throw AppException.NotFound("User");
        return new AdminMeDto(u.Id, u.UserName, u.Email, u.Role);
    }

    public async Task ChangePasswordAsync(HttpContext http, int adminId, ChangePasswordRequest req, CancellationToken ct)
    {
        var user = await db.AdminUsers.FirstOrDefaultAsync(x => x.Id == adminId, ct) ?? throw AppException.NotFound("User");
        if (hasher.VerifyHashedPassword(user, user.PasswordHash, req.CurrentPassword) == PasswordVerificationResult.Failed)
            throw AppException.BadRequest("Current password is incorrect.");
        if (req.NewPassword == req.CurrentPassword)
            throw AppException.BadRequest("New password must be different from the current password.");

        user.PasswordHash = hasher.HashPassword(user, req.NewPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N"); // logs out other sessions
        user.UpdatedAt = DateTime.UtcNow;
        activity.Log(user.Id, "PasswordChanged", "AdminUser", user.Id);
        await db.SaveChangesAsync(ct);

        // Re-issue this session's cookie with the new stamp.
        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, BuildPrincipal(user),
            new AuthenticationProperties { IsPersistent = true });
    }

    public static ClaimsPrincipal BuildPrincipal(AdminUser user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new(ClaimTypes.Role, user.Role),
            new(ClaimsExtensions.SecurityStampClaim, user.SecurityStamp),
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    private static readonly string DummyHash = new PasswordHasher<AdminUser>().HashPassword(new AdminUser(), Guid.NewGuid().ToString());
}
