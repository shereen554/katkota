namespace Ecommerce.Application.Catalog;

public sealed record CompanyInput(string Name, string? LogoUrl, string? Description, string? Website, bool IsActive, int PreparationDays = 2);
public sealed record BrandInput(string Name, int CompanyId, string? LogoUrl, string? Description, bool IsActive);
public sealed record CategoryInput(string Name, string Slug, string? Description, string? ImageUrl, int? ParentCategoryId, bool IsActive);
public sealed record ProductInput(string Name, string Slug, string? ShortDescription, string? Description, int? BrandId, int CategoryId, bool IsActive, bool IsFeatured);

public sealed record CompanyView(int Id, string Name, string? LogoUrl, string? Description, string? Website, bool IsActive, int PreparationDays, DateTime CreatedAt, DateTime? UpdatedAt);
public sealed record BrandView(int Id, string Name, string? LogoUrl, string? Description, int[] CompanyIds, bool IsActive, DateTime CreatedAt, DateTime? UpdatedAt);
public sealed record CategoryView(int Id, string Name, string Slug, string? Description, string? ImageUrl, int? ParentCategoryId, bool IsActive, DateTime CreatedAt, DateTime? UpdatedAt);
public sealed record ProductView(int Id, string Name, string Slug, string? ShortDescription, string? Description, int? BrandId, int CategoryId, bool IsActive, bool IsFeatured, DateTime CreatedAt, DateTime? UpdatedAt,
    bool IsPublished = false, DateTime? PublishedAt = null);

/// <summary>Url is an https link (no upload). ProductVariantId null = a general product image.</summary>
/// <summary>Image details the Admin can set; the file itself is uploaded separately.</summary>
public sealed record ProductImageInput(string? AltText, Guid? ProductVariantId, int SortOrder, bool IsMain);
public sealed record ProductImageView(Guid Id, int ProductId, Guid? ProductVariantId, string Url, string? AltText,
    bool IsMain, int SortOrder, DateTime CreatedAt, DateTime? UpdatedAt);
