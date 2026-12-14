namespace Ecommerce.Application.Catalog;

/// <summary>Price is what the Customer pays now; OriginalPrice and DiscountPercent are set only during an active discount.</summary>
public sealed record StorefrontOfferView(int CompanyId, string CompanyName, decimal Price,
    int StockQuantity, decimal? OriginalPrice, int? DiscountPercent, DateTime? DiscountEndsAt);
public sealed record StorefrontVariantView(Guid Id, string Sku,
    IReadOnlyList<VariantOptionView> Options, IReadOnlyList<StorefrontOfferView> Offers);

/// <summary>VariantId null = a general product image; otherwise show it when that variant is chosen.</summary>
public sealed record StorefrontImageView(Guid Id, string Url, string? AltText, Guid? VariantId, bool IsMain);

/// <summary>
/// StartingPrice is the lowest price to pay among the visible offers ("starts from"). IsAvailable is false when every
/// visible offer has zero stock: the product is shown as unavailable until the out-of-stock period ends.
/// </summary>
public sealed record StorefrontProductView(int Id, string Name, string Slug, string? ShortDescription,
    string? Description, int CategoryId, string CategoryName, int? BrandId, string? BrandName,
    decimal StartingPrice, decimal? StartingOriginalPrice, int? StartingDiscountPercent,
    IReadOnlyList<StorefrontVariantView> Variants,
    bool IsFeatured = false, string? MainImageUrl = null, IReadOnlyList<StorefrontImageView>? Images = null,
    bool IsAvailable = true);

/// <summary>
/// OutOfStockVisibleFor: how long a product whose visible offers all have zero stock stays on the storefront as
/// unavailable (IsAvailable = false) before it is hidden. Zero hides it as soon as it runs out.
/// </summary>
public sealed record StorefrontSettings(TimeSpan OutOfStockVisibleFor);

public enum StorefrontSort { Relevance, Name, PriceAsc, PriceDesc, Newest }

/// <summary>
/// Optional, independent filters; when several are given a product must match all of them.
/// Search is the smart search text; MinPrice/MaxPrice apply to the product's "starts from" price.
/// </summary>
public sealed record StorefrontFilter(int? CompanyId = null, int? BrandId = null, int? CategoryId = null,
    string? Search = null, decimal? MinPrice = null, decimal? MaxPrice = null, StorefrontSort? Sort = null,
    bool? Featured = null);

/// <summary>Total is the number of matching products on all pages; DidYouMean is set when the search fixed the text.</summary>
public sealed record StorefrontPage(IReadOnlyList<StorefrontProductView> Items, int Total, string? DidYouMean);

/// <summary>Database-level filters. ProductIds limits to those products (search matches).</summary>
public sealed record StorefrontQuery(int? CompanyId, int? BrandId, IReadOnlyCollection<int>? CategoryIds,
    decimal? MinPrice, decimal? MaxPrice, bool? Featured, IReadOnlyCollection<int>? ProductIds = null);

public sealed record StorefrontCandidate(int Id, string Name, decimal StartingPrice, DateTime CreatedAt);

/// <summary>ProductCount counts visible products in the Category and every Category below it.</summary>
public sealed record StorefrontCategoryView(int Id, string Name, string Slug, string? ImageUrl,
    int? ParentCategoryId, int ProductCount);
public sealed record StorefrontBrandView(int Id, string Name, string? LogoUrl, int ProductCount);

public sealed record SuggestedProductView(int Id, string Name, string Slug, string? BrandName, string CategoryName,
    decimal StartingPrice, decimal? StartingOriginalPrice, string? MainImageUrl);
public sealed record SuggestedFacetView(int Id, string Name);

/// <summary>Autocomplete for the search box. DidYouMean is the corrected text, or null.</summary>
public sealed record SearchSuggestionsView(string Query, string? DidYouMean,
    IReadOnlyList<SuggestedProductView> Products, IReadOnlyList<SuggestedFacetView> Categories,
    IReadOnlyList<SuggestedFacetView> Brands);

public sealed record CategoryNode(int Id, int? ParentCategoryId);
