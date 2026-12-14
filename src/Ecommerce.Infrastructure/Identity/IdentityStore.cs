using System.Data;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Ecommerce.Application.Common;
using Ecommerce.Application.Identity;
using Ecommerce.Domain.Catalog;
using Ecommerce.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ecommerce.Infrastructure.Identity;

public sealed class IdentityStore(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    RoleManager<IdentityRole<Guid>> roles,
    EcommerceDbContext db) : IIdentityStore
{
    public async Task<IApplicationTransaction> BeginSerializableAsync(CancellationToken ct) =>
        new Transaction(await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct));

    public async Task<AccountView?> FindUserByEmailAsync(string email) => View(await users.FindByEmailAsync(email));
    public async Task<AccountView?> FindUserByIdAsync(Guid id) => View(await users.FindByIdAsync(id.ToString()));
    public async Task<AccountView?> FindUserByPrincipalAsync(ClaimsPrincipal principal) => View(await users.GetUserAsync(principal));

    public async Task<IdentityWriteResult> CreateUserAsync(Guid id, string fullName, string email, string password) =>
        Result(await users.CreateAsync(new ApplicationUser
        {
            Id = id, FullName = fullName, Email = email, UserName = email
        }, password));

    public async Task<IdentityWriteResult> AddUserToRoleAsync(Guid userId, string roleName)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        return user is null ? IdentityWriteResult.Failed : Result(await users.AddToRoleAsync(user, roleName));
    }
    public async Task<IdentityWriteResult> RemoveUserFromRoleAsync(Guid userId, string roleName)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        return user is null ? IdentityWriteResult.Failed : Result(await users.RemoveFromRoleAsync(user, roleName));
    }
    public async Task<bool> IsInRoleAsync(Guid userId, string roleName)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        return user is not null && await users.IsInRoleAsync(user, roleName);
    }
    public async Task<bool> CheckPasswordAsync(Guid userId, string password)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        return user is not null && (await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true)).Succeeded;
    }
    public async Task<bool> HasTwoFactorAsync(Guid userId)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        return user is not null && await users.GetTwoFactorEnabledAsync(user);
    }
    public async Task<bool> IsLockedOutAsync(Guid userId)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        return user is null || await users.IsLockedOutAsync(user);
    }
    public async Task<ClaimsPrincipal?> CreatePrincipalAsync(Guid userId)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        return user is null ? null : await signIn.CreateUserPrincipalAsync(user);
    }
    public async Task<Guid?> ValidatePrincipalAsync(ClaimsPrincipal principal) =>
        (await signIn.ValidateSecurityStampAsync(principal))?.Id;

    private const string RefreshProvider = "EcommerceJwt";
    private const string RefreshName = "RefreshToken";

    public async Task<string> IssueRefreshTokenAsync(Guid userId)
    {
        var user = await users.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException("User not found.");
        var token = NewRefreshToken(userId);
        var result = await users.SetAuthenticationTokenAsync(user, RefreshProvider, RefreshName,
            StoredRefreshToken(token, await users.GetSecurityStampAsync(user)));
        if (!result.Succeeded) throw new InvalidOperationException("Could not save refresh token.");
        return token;
    }

    public async Task<Guid?> ValidateRefreshTokenAsync(string token)
    {
        if (!TryReadUserId(token, out var userId)) return null;
        var stored = await db.UserTokens.AsNoTracking()
            .Where(x => x.UserId == userId && x.LoginProvider == RefreshProvider && x.Name == RefreshName)
            .Select(x => x.Value).SingleOrDefaultAsync();
        var user = await users.FindByIdAsync(userId.ToString());
        return user is not null && TokenMatches(stored, token, await users.GetSecurityStampAsync(user)) ? userId : null;
    }

    public async Task<string?> RotateRefreshTokenAsync(string oldToken, Guid userId)
    {
        if (!TryReadUserId(oldToken, out var parsedId) || parsedId != userId) return null;
        var replacement = NewRefreshToken(userId);
        var oldHash = Hash(oldToken);
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return null;
        var stamp = await users.GetSecurityStampAsync(user);
        var storedReplacement = StoredRefreshToken(replacement, stamp);
        var updated = await db.UserTokens
            .Where(x => x.UserId == userId && x.LoginProvider == RefreshProvider && x.Name == RefreshName &&
                x.Value != null && x.Value.StartsWith(oldHash + ":") && x.Value.EndsWith(":" + Hash(stamp)))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Value, storedReplacement));
        return updated == 1 ? replacement : null;
    }

    private static string NewRefreshToken(Guid userId) =>
        $"{userId:N}.{Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)).TrimEnd('=').Replace('+', '-').Replace('/', '_')}";

    private static string StoredRefreshToken(string token, string stamp) =>
        $"{Hash(token)}:{DateTimeOffset.UtcNow.AddDays(7).ToUnixTimeSeconds()}:{Hash(stamp)}";

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static bool TryReadUserId(string token, out Guid id)
    {
        id = default;
        return token.Length is >= 80 and <= 120 && token[32] == '.' && Guid.TryParseExact(token[..32], "N", out id);
    }

    private static bool TokenMatches(string? stored, string token, string stamp)
    {
        if (stored is null) return false;
        var parts = stored.Split(':');
        return parts.Length == 3 && long.TryParse(parts[1], out var expiry) &&
            DateTimeOffset.UtcNow.ToUnixTimeSeconds() < expiry &&
            CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(parts[0]), Encoding.ASCII.GetBytes(Hash(token))) &&
            CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(parts[2]), Encoding.ASCII.GetBytes(Hash(stamp)));
    }

    public async Task<string[]> GetUserRoleNamesAsync(Guid userId)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        return user is null ? [] : (await users.GetRolesAsync(user)).ToArray();
    }

    public async Task<IReadOnlyList<RoleView>> ListRolesAsync() =>
        await roles.Roles.OrderBy(x => x.Name)
            .Select(x => new RoleView(x.Id, x.Name!, x.NormalizedName!)).ToListAsync();
    public async Task<RoleView?> FindRoleAsync(Guid id) => View(await roles.FindByIdAsync(id.ToString()));
    public async Task<IdentityWriteResult> CreateRoleAsync(Guid id, string name) =>
        Result(await roles.CreateAsync(new IdentityRole<Guid> { Id = id, Name = name }));
    public async Task<IdentityWriteResult> RenameRoleAsync(Guid id, string name)
    {
        var role = await roles.FindByIdAsync(id.ToString());
        if (role is null) return IdentityWriteResult.Failed;
        role.Name = name;
        return Result(await roles.UpdateAsync(role));
    }
    public async Task<IdentityWriteResult> DeleteRoleAsync(Guid id)
    {
        var role = await roles.FindByIdAsync(id.ToString());
        return role is null ? IdentityWriteResult.Failed : Result(await roles.DeleteAsync(role));
    }
    public async Task<IReadOnlyList<RoleView>> ListUserRolesAsync(Guid userId) =>
        await (from membership in db.UserRoles
               join role in db.Roles on membership.RoleId equals role.Id
               where membership.UserId == userId
               orderby role.Name
               select new RoleView(role.Id, role.Name!, role.NormalizedName!)).ToListAsync();
    public Task<bool> RoleHasMembersAsync(Guid roleId) => db.UserRoles.AnyAsync(x => x.RoleId == roleId);
    public Task<bool> HasOtherActiveAdminAsync(Guid roleId, Guid userId) =>
        (from membership in db.UserRoles
         join other in db.Users on membership.UserId equals other.Id
         where membership.RoleId == roleId && other.Id != userId && other.IsActive
         select other.Id).AnyAsync();

    public Task<bool> CompanyUserExistsAsync(int companyId, Guid userId) =>
        db.CompanyUsers.AnyAsync(x => x.CompanyId == companyId && x.UserId == userId);
    public Task<bool> CompanyIsActiveAsync(int companyId) =>
        db.Companies.AnyAsync(x => x.Id == companyId && x.IsActive);
    public Task AddCompanyUserAsync(int companyId, Guid userId)
    {
        db.CompanyUsers.Add(new CompanyUser { CompanyId = companyId, UserId = userId });
        return db.SaveChangesAsync();
    }
    public async Task RemoveCompanyUserAsync(int companyId, Guid userId)
    {
        var link = await db.CompanyUsers.SingleAsync(x => x.CompanyId == companyId && x.UserId == userId);
        db.CompanyUsers.Remove(link);
        await db.SaveChangesAsync();
    }
    public async Task<IReadOnlyList<Guid>> ListCompanyUserIdsAsync(int companyId) =>
        await db.CompanyUsers.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.UserId).Select(x => x.UserId).ToListAsync();

    // The Company soft-delete filter hides memberships of deleted Companies.
    public async Task<IReadOnlyList<UserCompanyView>> ListUserCompaniesAsync(Guid userId) =>
        await db.CompanyUsers.AsNoTracking().Where(x => x.UserId == userId)
            .OrderBy(x => x.Company.Name).ThenBy(x => x.CompanyId)
            .Select(x => new UserCompanyView(x.CompanyId, x.Company.Name, x.Company.IsActive)).ToListAsync();

    public async Task<UserPage> ListUsersAsync(string? search, string? role, int skip, int take, CancellationToken ct)
    {
        var query = db.Users.AsNoTracking();
        if (search is not null)
            foreach (var pattern in SearchNormalization.WordPatterns(search))
                query = query.Where(u => EF.Functions.Like(u.SearchName, pattern, "\\"));
        if (role is not null)
        {
            var normalized = role.ToUpperInvariant();
            query = query.Where(u => db.UserRoles.Any(ur => ur.UserId == u.Id &&
                db.Roles.Any(r => r.Id == ur.RoleId && r.NormalizedName == normalized)));
        }
        var total = await query.CountAsync(ct);
        var page = await query.OrderBy(u => u.FullName).ThenBy(u => u.Email).Skip(skip).Take(take).ToListAsync(ct);
        return new(await DetailsAsync(page, ct), total);
    }

    public async Task<UserListItem?> GetUserAsync(Guid id, CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, ct);
        return user is null ? null : (await DetailsAsync([user], ct))[0];
    }

    private async Task<IReadOnlyList<UserListItem>> DetailsAsync(IReadOnlyList<ApplicationUser> page, CancellationToken ct)
    {
        var ids = page.Select(u => u.Id).ToArray();
        var roleRows = await db.UserRoles.AsNoTracking().Where(ur => ids.Contains(ur.UserId))
            .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name }).ToListAsync(ct);
        var companyRows = await db.CompanyUsers.AsNoTracking().Where(x => ids.Contains(x.UserId))
            .Select(x => new { x.UserId, View = new UserCompanyView(x.CompanyId, x.Company.Name, x.Company.IsActive) })
            .ToListAsync(ct);
        var now = DateTimeOffset.UtcNow;
        return page.Select(u => new UserListItem(u.Id, u.FullName, u.Email ?? "", u.IsActive,
            u.LockoutEnd is { } end && end > now,
            roleRows.Where(r => r.UserId == u.Id).Select(r => r.Name ?? "").OrderBy(n => n).ToArray(),
            companyRows.Where(c => c.UserId == u.Id).Select(c => c.View).OrderBy(c => c.Name).ToArray())).ToArray();
    }

    private const string ResetPurpose = "ResetPasswordCode";

    public async Task<string> GeneratePasswordResetCodeAsync(Guid userId)
    {
        var user = await users.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException("User not found.");
        return await users.GenerateUserTokenAsync(user, TokenOptions.DefaultEmailProvider, ResetPurpose);
    }

    public async Task<bool> VerifyPasswordResetCodeAsync(Guid userId, string code)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        return user is not null &&
            await users.VerifyUserTokenAsync(user, TokenOptions.DefaultEmailProvider, ResetPurpose, code);
    }

    public async Task<IdentityWriteResult> ResetPasswordAsync(Guid userId, string newPassword)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return IdentityWriteResult.Failed;
        // The 6-digit code was already checked; Identity's own reset token makes the change and updates the
        // security stamp, which ends every refresh token and makes the code unusable again.
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var result = Result(await users.ResetPasswordAsync(user, token, newPassword));
        if (result != IdentityWriteResult.Success) return result;
        await users.SetLockoutEndDateAsync(user, null);
        await users.ResetAccessFailedCountAsync(user);
        await db.UserTokens.Where(x => x.UserId == userId && x.LoginProvider == RefreshProvider)
            .ExecuteDeleteAsync();
        return result;
    }

    private static AccountView? View(ApplicationUser? x) =>
        x is null ? null : new(x.Id, x.FullName, x.Email ?? "", x.IsActive);
    private static RoleView? View(IdentityRole<Guid>? x) =>
        x is null ? null : new(x.Id, x.Name ?? "", x.NormalizedName ?? "");
    private static IdentityWriteResult Result(IdentityResult result) =>
        result.Succeeded ? IdentityWriteResult.Success :
        result.Errors.Any(x => x.Code == "DuplicateRoleName") ? IdentityWriteResult.DuplicateName :
        IdentityWriteResult.Failed;

    private sealed class Transaction(IDbContextTransaction transaction) : IApplicationTransaction
    {
        public Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);
        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
