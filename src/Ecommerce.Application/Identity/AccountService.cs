using System.Security.Claims;
using Ecommerce.Application.Common;

namespace Ecommerce.Application.Identity;

public sealed class AccountService(IIdentityStore store, IEmailSender email)
{
    /// <summary>How long a password reset code is valid (the Identity email code allows about this long).</summary>
    public const int ResetCodeMinutes = 6;

    /// <summary>
    /// Sends a 6-digit reset code to an active account. Says nothing about whether the email exists, so the caller
    /// always answers the same way.
    /// </summary>
    public async Task ForgotPasswordAsync(string emailAddress, CancellationToken ct)
    {
        var user = await store.FindUserByEmailAsync(emailAddress.Trim());
        if (user is not { IsActive: true }) return;
        var code = await store.GeneratePasswordResetCodeAsync(user.Id);
        await email.SendAsync(user.Email, "password_reset", new Dictionary<string, string>
        {
            ["name"] = user.FullName, ["code"] = code, ["minutes"] = ResetCodeMinutes.ToString()
        }, ct);
    }

    /// <summary>
    /// Sets a new password with the emailed code. Every failure (unknown email, inactive user, wrong or expired code)
    /// returns the same invalid_reset_code. On success, existing refresh tokens are revoked and the lockout cleared.
    /// </summary>
    public async Task<Outcome<bool>> ResetPasswordAsync(string emailAddress, string code, string newPassword)
    {
        var invalid = Outcome<bool>.Fail(FailureKind.Invalid, "invalid_reset_code", "ResetCodeInvalid");
        var user = await store.FindUserByEmailAsync(emailAddress.Trim());
        if (user is not { IsActive: true } || !await store.VerifyPasswordResetCodeAsync(user.Id, code.Trim()))
            return invalid;
        return await store.ResetPasswordAsync(user.Id, newPassword) == IdentityWriteResult.Success
            ? Outcome<bool>.Success(true)
            : Outcome<bool>.Fail(FailureKind.Invalid, "password_reset_failed", "PasswordResetFailed");
    }

    public async Task<Outcome<AccountDetails>> RegisterAsync(string fullName, string email, string password, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var id = Guid.NewGuid();
        var name = fullName.Trim();
        var address = email.Trim();
        if (await store.CreateUserAsync(id, name, address, password) != IdentityWriteResult.Success)
            return Outcome<AccountDetails>.Fail(FailureKind.Invalid, "registration_failed", "RegisterFailed");
        if (await store.AddUserToRoleAsync(id, "Customer") != IdentityWriteResult.Success)
            return Outcome<AccountDetails>.Fail(FailureKind.Unexpected, "registration_failed", "TryLater");
        await tx.CommitAsync(ct);
        return Outcome<AccountDetails>.Success(new(id, name, address, ["Customer"]));
    }

    public async Task<AuthSession?> LoginAsync(string email, string password)
    {
        var user = await store.FindUserByEmailAsync(email.Trim());
        if (user is null || !user.IsActive || !await store.CheckPasswordAsync(user.Id, password) ||
            await store.HasTwoFactorAsync(user.Id))
            return null;
        var principal = await store.CreatePrincipalAsync(user.Id);
        return principal is null ? null : new(principal, await store.IssueRefreshTokenAsync(user.Id));
    }

    public async Task<AuthSession?> RefreshAsync(string refreshToken)
    {
        var userId = await store.ValidateRefreshTokenAsync(refreshToken);
        if (userId is null) return null;
        var user = await store.FindUserByIdAsync(userId.Value);
        if (user is null || !user.IsActive || await store.IsLockedOutAsync(user.Id))
            return null;
        var principal = await store.CreatePrincipalAsync(user.Id);
        if (principal is null) return null;
        var replacement = await store.RotateRefreshTokenAsync(refreshToken, user.Id);
        return replacement is null ? null : new(principal, replacement);
    }

    public async Task<CurrentUserDetails?> MeAsync(ClaimsPrincipal principal)
    {
        var user = await store.FindUserByPrincipalAsync(principal);
        if (user is null || !user.IsActive) return null;
        return new(user.Id, user.FullName, user.Email, await store.GetUserRoleNamesAsync(user.Id),
            await store.ListUserCompaniesAsync(user.Id));
    }

    public async Task<bool> IsCurrentAdminAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true) return false;
        var userId = await store.ValidatePrincipalAsync(principal);
        if (userId is null) return false;
        var user = await store.FindUserByIdAsync(userId.Value);
        return user is { IsActive: true } && !await store.IsLockedOutAsync(userId.Value) &&
            await store.IsInRoleAsync(userId.Value, "Admin");
    }

    /// <summary>The current authenticated user id (for audit fields such as "changed by"), or null.</summary>
    public async Task<Guid?> CurrentUserIdAsync(ClaimsPrincipal principal) =>
        principal.Identity?.IsAuthenticated == true ? await store.ValidatePrincipalAsync(principal) : null;

    /// <summary>The current active, unlocked Customer account id, or null.</summary>
    public async Task<Guid?> CurrentCustomerIdAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true) return null;
        var userId = await store.ValidatePrincipalAsync(principal);
        if (userId is null) return null;
        var user = await store.FindUserByIdAsync(userId.Value);
        return user is { IsActive: true } && !await store.IsLockedOutAsync(userId.Value) &&
            await store.IsInRoleAsync(userId.Value, "Customer") ? userId : null;
    }

    public async Task<bool> CanManageCompanyAsync(ClaimsPrincipal principal, int companyId)
    {
        if (companyId <= 0 || principal.Identity?.IsAuthenticated != true) return false;
        var userId = await store.ValidatePrincipalAsync(principal);
        if (userId is null) return false;
        var user = await store.FindUserByIdAsync(userId.Value);
        if (user is not { IsActive: true } || await store.IsLockedOutAsync(userId.Value)) return false;
        if (!await store.CompanyIsActiveAsync(companyId)) return false;
        return await store.IsInRoleAsync(userId.Value, "Admin") ||
            (await store.IsInRoleAsync(userId.Value, "Company") &&
             await store.CompanyUserExistsAsync(companyId, userId.Value));
    }
}
