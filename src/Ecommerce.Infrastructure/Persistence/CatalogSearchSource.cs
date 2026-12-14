using Ecommerce.Application.Catalog;
using Ecommerce.Application.Catalog.Search;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Infrastructure.Persistence;

/// <summary>
/// Builds the search index from the visible catalog and keeps it in memory, rebuilt in the background at most once a
/// minute, so typing in the search box does not hit the database for every key and no request waits for a rebuild
/// (except the very first). Catalog changes reach the search within about a minute; results are always re-checked
/// against the database before they are shown.
/// </summary>
public sealed class CatalogSearchSource(IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<CatalogSearchSource> logger) : ICatalogSearchSource
{
    private readonly RefreshingValue<CatalogSearchIndex> index = new(TimeSpan.FromMinutes(1), scopes, clock, logger,
        (services, ct) => BuildAsync(services.GetRequiredService<EcommerceDbContext>(),
            services.GetRequiredService<StorefrontSettings>(), clock, ct));

    public Task<CatalogSearchIndex> GetIndexAsync(CancellationToken ct) => index.GetAsync(ct);

    private static async Task<CatalogSearchIndex> BuildAsync(EcommerceDbContext db, StorefrontSettings settings,
        TimeProvider clock, CancellationToken ct)
    {
        var products = await StorefrontStore.Visible(db, StorefrontStore.OutOfStockCutoff(settings, clock))
            .Select(p => new
            {
                p.Id, p.Name, p.BrandId, BrandName = p.Brand == null ? null : p.Brand.Name, p.CategoryId,
                p.ShortDescription,
                Skus = p.Variants.Where(v => v.IsActive).Select(v => v.Sku).ToList(),
                Options = p.Variants.Where(v => v.IsActive).SelectMany(v => v.AttributeValues)
                    .Select(a => a.AttributeValue.Value).Distinct().ToList()
            })
            .AsSplitQuery().ToListAsync(ct);
        var categories = await db.Categories.AsNoTracking()
            .Select(c => new { c.Id, c.Name, c.ParentCategoryId, c.IsActive }).ToListAsync(ct);
        var byId = categories.ToDictionary(c => c.Id);

        // A product is also found by the names of the Categories above its own (e.g. "Electronics" > "Phones").
        IReadOnlyList<string> Path(int categoryId)
        {
            var names = new List<string>();
            var seen = new HashSet<int>();
            for (int? id = categoryId; id is { } current && seen.Add(current) && byId.TryGetValue(current, out var c);
                 id = c.ParentCategoryId)
                names.Add(c.Name);
            return names;
        }

        var documents = products.Select(p => new SearchDocument(p.Id, p.Name, p.BrandId, p.BrandName,
            Path(p.CategoryId), p.Skus, p.Options, p.ShortDescription)).ToArray();

        var usedCategories = products.SelectMany(p => Path(p.CategoryId).Count > 0 ? AncestorIds(p.CategoryId) : [])
            .ToHashSet();
        var categoryFacets = categories.Where(c => c.IsActive && usedCategories.Contains(c.Id))
            .Select(c => new SearchFacet(c.Id, c.Name)).ToArray();
        var brandFacets = products.Where(p => p.BrandId is not null)
            .GroupBy(p => p.BrandId!.Value).Select(g => new SearchFacet(g.Key, g.First().BrandName!)).ToArray();
        return new CatalogSearchIndex(documents, categoryFacets, brandFacets);

        IEnumerable<int> AncestorIds(int categoryId)
        {
            var seen = new HashSet<int>();
            for (int? id = categoryId; id is { } current && seen.Add(current) && byId.TryGetValue(current, out var c);
                 id = c.ParentCategoryId)
                yield return current;
        }
    }
}
