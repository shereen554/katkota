using System.Security.Claims;
using Ecommerce.Application.Common;

namespace Ecommerce.Application.Identity;

public sealed record AccountView(Guid Id, string FullName, string Email, bool IsActive);
public sealed record AccountDetails(Guid Id, string FullName, string Email, string[] Roles);

/// <summary>A Company the user belongs to. Inactive Companies are listed but cannot be managed.</summary>
public sealed record UserCompanyView(int Id, string Name, bool IsActive);

/// <summary>The signed-in user, with the Companies they belong to (empty for most users).</summary>
public sealed record CurrentUserDetails(Guid Id, string FullName, string Email, string[] Roles,
    IReadOnlyList<UserCompanyView> Companies);
public sealed record AuthSession(ClaimsPrincipal Principal, string RefreshToken);

/// <summary>A user in the Admin's user list. IsLockedOut: blocked for a while after too many wrong passwords.</summary>
public sealed record UserListItem(Guid Id, string FullName, string Email, bool IsActive, bool IsLockedOut,
    string[] Roles, IReadOnlyList<UserCompanyView> Companies);
public sealed record UserPage(IReadOnlyList<UserListItem> Items, int Total);

/// <summary>Sends account emails. Until an email provider is connected, messages are only written to the log.</summary>
public interface IEmailSender
{
    Task SendAsync(string email, string template, IReadOnlyDictionary<string, string> values, CancellationToken ct);
}
public sealed record RoleView(Guid Id, string Name, string NormalizedName);
public enum IdentityWriteResult { Success, DuplicateName, Failed }

public interface IIdentityStore
{
    Task<IApplicationTransaction> BeginSerializableAsync(CancellationToken ct);
    Task<AccountView?> FindUserByEmailAsync(string email);
    Task<AccountView?> FindUserByIdAsync(Guid id);
    Task<AccountView?> FindUserByPrincipalAsync(ClaimsPrincipal principal);
    Task<IdentityWriteResult> CreateUserAsync(Guid id, string fullName, string email, string password);
    Task<IdentityWriteResult> AddUserToRoleAsync(Guid userId, string roleName);
    Task<IdentityWriteResult> RemoveUserFromRoleAsync(Guid userId, string roleName);
    Task<bool> IsInRoleAsync(Guid userId, string roleName);
    Task<bool> CheckPasswordAsync(Guid userId, string password);
    Task<bool> HasTwoFactorAsync(Guid userId);
    Task<bool> IsLockedOutAsync(Guid userId);
    Task<ClaimsPrincipal?> CreatePrincipalAsync(Guid userId);
    Task<Guid?> ValidatePrincipalAsync(ClaimsPrincipal principal);
    Task<Guid?> ValidateRefreshTokenAsync(string token);
    Task<string> IssueRefreshTokenAsync(Guid userId);
    Task<string?> RotateRefreshTokenAsync(string oldToken, Guid userId);
    Task<string[]> GetUserRoleNamesAsync(Guid userId);

    Task<IReadOnlyList<RoleView>> ListRolesAsync();
    Task<RoleView?> FindRoleAsync(Guid id);
    Task<IdentityWriteResult> CreateRoleAsync(Guid id, string name);
    Task<IdentityWriteResult> RenameRoleAsync(Guid id, string name);
    Task<IdentityWriteResult> DeleteRoleAsync(Guid id);
    Task<IReadOnlyList<RoleView>> ListUserRolesAsync(Guid userId);
    Task<bool> RoleHasMembersAsync(Guid roleId);
    Task<bool> HasOtherActiveAdminAsync(Guid roleId, Guid userId);
    Task<bool> CompanyUserExistsAsync(int companyId, Guid userId);
    Task<bool> CompanyIsActiveAsync(int companyId);
    Task AddCompanyUserAsync(int companyId, Guid userId);
    Task RemoveCompanyUserAsync(int companyId, Guid userId);
    Task<IReadOnlyList<Guid>> ListCompanyUserIdsAsync(int companyId);
    Task<IReadOnlyList<UserCompanyView>> ListUserCompaniesAsync(Guid userId);

    /// <summary>Users sorted by name; search matches part of the name or email; role is a role name.</summary>
    Task<UserPage> ListUsersAsync(string? search, string? role, int skip, int take, CancellationToken ct);
    Task<UserListItem?> GetUserAsync(Guid id, CancellationToken ct);

    /// <summary>A 6-digit code for resetting the password, valid for a few minutes (changes with each password change).</summary>
    Task<string> GeneratePasswordResetCodeAsync(Guid userId);
    Task<bool> VerifyPasswordResetCodeAsync(Guid userId, string code);
    /// <summary>Sets a new password, signs the user out everywhere (refresh tokens stop working) and clears lockout.</summary>
    Task<IdentityWriteResult> ResetPasswordAsync(Guid userId, string newPassword);
}
