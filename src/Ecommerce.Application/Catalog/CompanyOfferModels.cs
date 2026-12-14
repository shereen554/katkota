namespace Ecommerce.Application.Catalog;

/// <summary>Discount dates are UTC. Sending no DiscountPrice removes any discount.</summary>
public sealed record CompanyOfferInput(decimal Price, int StockQuantity, bool IsActive,
    decimal? DiscountPrice = null, DateTime? DiscountStartsAt = null, DateTime? DiscountEndsAt = null);

public sealed record CompanyOfferView(int CompanyId, Guid ProductVariantId, decimal Price,
    int StockQuantity, bool IsActive, decimal? DiscountPrice, DateTime? DiscountStartsAt,
    DateTime? DiscountEndsAt, int? DiscountPercent, bool IsDiscountActive, decimal EffectivePrice);

/// <summary>
/// Optional, independent filters for the products a Company may offer; several must all match.
/// HasOffer true = products where the Company has at least one offer; false = products where it has none.
/// </summary>
public sealed record CompanyCatalogFilter(string? Search = null, int? CategoryId = null, int? BrandId = null,
    bool? HasOffer = null);

/// <summary>Offer is this Company's offer for the variant, or null when it does not sell it yet.</summary>
public sealed record CompanyCatalogVariantView(Guid Id, string Sku, string? Barcode, bool IsActive,
    IReadOnlyList<VariantOptionView> Options, CompanyOfferView? Offer);

/// <summary>A product this Company may offer: unbranded, or of a Brand linked to the Company.</summary>
public sealed record CompanyCatalogProductView(int Id, string Name, string Slug, int CategoryId,
    string CategoryName, int? BrandId, string? BrandName, bool IsActive,
    IReadOnlyList<CompanyCatalogVariantView> Variants, bool IsPublished = false);
