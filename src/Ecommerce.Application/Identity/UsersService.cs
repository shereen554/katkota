namespace Ecommerce.Application.Identity;

/// <summary>Admin user directory: search and read users with their roles and Companies.</summary>
public sealed class UsersService(IIdentityStore store)
{
    public const int MaxSearchLength = 100;

    public Task<UserPage> ListAsync(string? search, string? role, int page, int pageSize, CancellationToken ct) =>
        // Name or email, ignoring Arabic letter variants, diacritics and case (same rule as every search).
        store.ListUsersAsync(Catalog.ArabicSearch.NormalizeOrNull(search),
            string.IsNullOrWhiteSpace(role) ? null : role.Trim(), (page - 1) * pageSize, pageSize, ct);

    public Task<UserListItem?> GetAsync(Guid userId, CancellationToken ct) => store.GetUserAsync(userId, ct);
}
