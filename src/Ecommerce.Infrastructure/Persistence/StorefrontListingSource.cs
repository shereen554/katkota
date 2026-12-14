using System.Globalization;
using Ecommerce.Application.Catalog;
using Ecommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Infrastructure.Persistence;

/// <summary>One visible product as the storefront list needs it. CompanyIds: Companies whose offer keeps it visible.</summary>
internal sealed record ListingItem(int Id, string Name, int CategoryId, int? BrandId, DateTime CreatedAt,
    bool IsFeatured, decimal StartingPrice, int[] CompanyIds);

/// <summary>
/// Every visible product with its "starts from" price, pre-sorted for each list order, plus counts per Category.
/// Listing, filtering and paging run on this copy instead of recalculating prices over every offer per request.
/// </summary>
internal sealed class StorefrontListing
{
    public required ListingItem[] ByName { get; init; }
    public required ListingItem[] ByPriceAsc { get; init; }
    public required ListingItem[] ByPriceDesc { get; init; }
    public required ListingItem[] Newest { get; init; }
    public required IReadOnlyDictionary<int, ListingItem> ById { get; init; }
    public required IReadOnlyDictionary<int, int> CountByCategory { get; init; }
    public required IReadOnlyDictionary<int, (string Name, string? LogoUrl)> Brands { get; init; }
}

/// <summary>
/// Builds <see cref="StorefrontListing"/> with the same rules as <see cref="StorefrontStore.Visible"/> and the
/// "starts from" price (lowest price to pay among active offers, discount included). Rebuilt in the background at
/// most once a minute, so list membership and order can lag catalog changes by about a minute; the products shown
/// are always re-read live from the database.
/// </summary>
public sealed class StorefrontListingSource(IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<StorefrontListingSource> logger)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(1);
    // Same order as the database's case-insensitive collation used before.
    private static readonly StringComparer NameOrder = StringComparer.Create(CultureInfo.InvariantCulture, true);

    private readonly RefreshingValue<StorefrontListing> listing = new(Lifetime, scopes, clock, logger,
        (services, ct) => BuildAsync(services.GetRequiredService<EcommerceDbContext>(),
            services.GetRequiredService<StorefrontSettings>(), clock, ct));

    internal Task<StorefrontListing> GetAsync(CancellationToken ct) => listing.GetAsync(ct);

    private static async Task<StorefrontListing> BuildAsync(EcommerceDbContext db, StorefrontSettings settings,
        TimeProvider clock, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var cutoff = StorefrontStore.OutOfStockCutoff(settings, clock);

        var products = await db.Products.AsNoTracking()
            .Where(p => p.IsPublished && p.IsActive && p.Category.IsActive && (p.Brand == null || p.Brand.IsActive))
            .Select(p => new { p.Id, p.Name, p.CategoryId, p.BrandId, p.CreatedAt, p.IsFeatured })
            .ToListAsync(ct);
        var offers = await db.CompanyVariantOffers.AsNoTracking()
            .Where(o => o.IsActive && o.Company.IsActive && o.ProductVariant.IsActive)
            .Select(o => new
            {
                o.ProductVariant.ProductId, o.CompanyId, o.Price, o.DiscountPrice, o.DiscountStartsAt,
                o.DiscountEndsAt, o.StockQuantity, o.OutOfStockSince
            })
            .ToListAsync(ct);
        var brands = await db.Brands.AsNoTracking().Where(b => b.IsActive)
            .Select(b => new { b.Id, b.Name, b.LogoUrl })
            .ToDictionaryAsync(b => b.Id, b => (b.Name, b.LogoUrl), ct);

        var byProduct = offers.ToLookup(o => o.ProductId);
        var items = new List<ListingItem>(products.Count);
        foreach (var p in products)
        {
            var productOffers = byProduct[p.Id];
            // Visible only while some offer has stock or ran out within the out-of-stock period.
            var companies = productOffers.Where(o => o.StockQuantity > 0 || o.OutOfStockSince > cutoff)
                .Select(o => o.CompanyId).Distinct().ToArray();
            if (companies.Length == 0) continue;
            var price = productOffers.Min(o => new CompanyVariantOffer
            {
                Price = o.Price, DiscountPrice = o.DiscountPrice, DiscountStartsAt = o.DiscountStartsAt,
                DiscountEndsAt = o.DiscountEndsAt
            }.EffectivePrice(now));
            items.Add(new ListingItem(p.Id, p.Name, p.CategoryId, p.BrandId, p.CreatedAt, p.IsFeatured, price,
                companies));
        }

        return new StorefrontListing
        {
            ByName = items.OrderBy(i => i.Name, NameOrder).ThenBy(i => i.Id).ToArray(),
            ByPriceAsc = items.OrderBy(i => i.StartingPrice).ThenBy(i => i.Name, NameOrder).ThenBy(i => i.Id).ToArray(),
            ByPriceDesc = items.OrderByDescending(i => i.StartingPrice).ThenBy(i => i.Name, NameOrder).ThenBy(i => i.Id)
                .ToArray(),
            Newest = items.OrderByDescending(i => i.CreatedAt).ThenBy(i => i.Id).ToArray(),
            ById = items.ToDictionary(i => i.Id),
            CountByCategory = items.GroupBy(i => i.CategoryId).ToDictionary(g => g.Key, g => g.Count()),
            Brands = brands
        };
    }

    internal static StringComparer NameComparer => NameOrder;
}
