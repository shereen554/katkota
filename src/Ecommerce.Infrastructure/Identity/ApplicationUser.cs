using Microsoft.AspNetCore.Identity;

namespace Ecommerce.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<Guid>
{
    /// <summary>Required, at most <see cref="MaxFullNameLength"/> characters (the API enforces the same limit).</summary>
    public string FullName { get; set; } = null!;
    public bool IsActive { get; set; } = true;

    /// <summary>Name and email normalized for search; filled by the database (computed column), never set in code.</summary>
    public string SearchName { get; private set; } = "";

    public const int MaxFullNameLength = 150;
}
