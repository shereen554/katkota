using Ecommerce.Application.Catalog;
using Ecommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Infrastructure.Persistence;

public sealed class StorefrontStore(EcommerceDbContext db, StorefrontSettings settings, TimeProvider clock,
    StorefrontListingSource listings) : IStorefrontStore
{
    /// <summary>
    /// What Customers can see. Shared with the search index so both use the same rule. An offer counts while it has
    /// stock, or while its stock ran out after <paramref name="outOfStockCutoff"/> (shown as unavailable).
    /// </summary>
    internal static IQueryable<Product> Visible(EcommerceDbContext db, DateTime outOfStockCutoff) =>
        db.Products.AsNoTracking()
        .Where(p => p.IsPublished && p.IsActive && p.Category.IsActive && (p.Brand == null || p.Brand.IsActive) &&
            p.Variants.Any(v => v.IsActive && v.CompanyOffers.Any(o => o.IsActive && o.Company.IsActive &&
                (o.StockQuantity > 0 || o.OutOfStockSince > outOfStockCutoff))));

    /// <summary>Products whose stock ran out before this UTC time are hidden.</summary>
    internal static DateTime OutOfStockCutoff(StorefrontSettings settings, TimeProvider clock) =>
        clock.GetUtcNow().UtcDateTime - settings.OutOfStockVisibleFor;

    private DateTime Cutoff => OutOfStockCutoff(settings, clock);

    private IQueryable<Product> Visible() => Visible(db, Cutoff);

    /// <summary>Applies the database-level filters to the in-memory listing, keeping the listing's order.</summary>
    private static IEnumerable<ListingItem> Filtered(IEnumerable<ListingItem> items, StorefrontQuery q)
    {
        if (q.CompanyId is { } company) items = items.Where(i => Array.IndexOf(i.CompanyIds, company) >= 0);
        if (q.BrandId is { } brand) items = items.Where(i => i.BrandId == brand);
        if (q.CategoryIds is { } categories)
        {
            var set = categories as ISet<int> ?? categories.ToHashSet();
            items = items.Where(i => set.Contains(i.CategoryId));
        }
        if (q.Featured is { } featured) items = items.Where(i => i.IsFeatured == featured);
        if (q.ProductIds is { } ids)
        {
            var set = ids as ISet<int> ?? ids.ToHashSet();
            items = items.Where(i => set.Contains(i.Id));
        }
        if (q.MinPrice is { } min) items = items.Where(i => i.StartingPrice >= min);
        if (q.MaxPrice is { } max) items = items.Where(i => i.StartingPrice <= max);
        return items;
    }

    public async Task<(int Total, IReadOnlyList<int> Ids)> PageAsync(StorefrontQuery query, StorefrontSort sort,
        DateTime now, int skip, int take, CancellationToken ct)
    {
        var listing = await listings.GetAsync(ct);
        var ordered = sort switch
        {
            StorefrontSort.PriceAsc => listing.ByPriceAsc,
            StorefrontSort.PriceDesc => listing.ByPriceDesc,
            StorefrontSort.Newest => listing.Newest,
            _ => listing.ByName
        };
        // One pass: count every match and keep only the requested page.
        var total = 0;
        var ids = new List<int>(take);
        foreach (var item in Filtered(ordered, query))
        {
            if (total >= skip && ids.Count < take) ids.Add(item.Id);
            total++;
        }
        return (total, ids);
    }

    public async Task<IReadOnlyList<StorefrontCandidate>> CandidatesAsync(StorefrontQuery query, DateTime now,
        CancellationToken ct)
    {
        var listing = await listings.GetAsync(ct);
        IEnumerable<ListingItem> items = query.ProductIds is { } ids
            ? ids.Where(listing.ById.ContainsKey).Select(id => listing.ById[id])
            : listing.ByName;
        return Filtered(items, query with { ProductIds = null })
            .Select(i => new StorefrontCandidate(i.Id, i.Name, i.StartingPrice, i.CreatedAt)).ToArray();
    }

    private static IQueryable<Product> WithDetails(IQueryable<Product> products) => products
        .Include(p => p.Category)
        .Include(p => p.Brand)
        .Include(p => p.Images)
        .Include(p => p.Variants.Where(v => v.IsActive))
            .ThenInclude(v => v.AttributeValues).ThenInclude(a => a.AttributeValue)
            .ThenInclude(a => a.AttributeDefinition)
        .Include(p => p.Variants.Where(v => v.IsActive))
            .ThenInclude(v => v.CompanyOffers.Where(o => o.IsActive && o.Company.IsActive))
            .ThenInclude(o => o.Company)
        .AsSplitQuery();

    public async Task<IReadOnlyList<Product>> ListByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct) =>
        await WithDetails(Visible().Where(p => ids.Contains(p.Id))).ToListAsync(ct);

    public async Task<IReadOnlyList<CategoryNode>> ListCategoryTreeAsync(CancellationToken ct) =>
        await db.Categories.AsNoTracking()
            .Select(c => new CategoryNode(c.Id, c.ParentCategoryId)).ToListAsync(ct);

    public Task<Product?> FindAsync(int productId, CancellationToken ct) =>
        WithDetails(Visible().Where(p => p.Id == productId)).SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Category>> ListActiveCategoriesAsync(CancellationToken ct) =>
        await db.Categories.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<int, int>> CountVisibleByCategoryAsync(CancellationToken ct) =>
        (await listings.GetAsync(ct)).CountByCategory;

    public async Task<IReadOnlyList<StorefrontBrandView>> ListBrandsAsync(IReadOnlyCollection<int>? categoryIds,
        CancellationToken ct)
    {
        var listing = await listings.GetAsync(ct);
        var items = Filtered(listing.ByName, new StorefrontQuery(null, null, categoryIds, null, null, null));
        return items.Where(i => i.BrandId is { } id && listing.Brands.ContainsKey(id))
            .GroupBy(i => i.BrandId!.Value)
            .Select(g => new StorefrontBrandView(g.Key, listing.Brands[g.Key].Name, listing.Brands[g.Key].LogoUrl,
                g.Count()))
            .OrderBy(b => b.Name, StorefrontListingSource.NameComparer).ToArray();
    }
}
