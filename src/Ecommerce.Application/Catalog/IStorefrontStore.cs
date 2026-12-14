using Ecommerce.Application.Catalog.Search;
using Ecommerce.Domain.Catalog;

namespace Ecommerce.Application.Catalog;

/// <summary>
/// Visible = published and active product, active Category, active Brand (when present), and at least one
/// active variant with an active offer from an active Company. When every such offer has zero stock, the product
/// stays visible only until StorefrontSettings.OutOfStockVisibleFor has passed since its stock ran out.
/// </summary>
public interface IStorefrontStore
{
    /// <summary>Visible products sorted and paged in the database, plus the total count.</summary>
    Task<(int Total, IReadOnlyList<int> Ids)> PageAsync(StorefrontQuery query, StorefrontSort sort, DateTime now,
        int skip, int take, CancellationToken ct);

    /// <summary>Every visible product matching the query, with its "starts from" price (for search results).</summary>
    Task<IReadOnlyList<StorefrontCandidate>> CandidatesAsync(StorefrontQuery query, DateTime now, CancellationToken ct);

    /// <summary>Visible products with variants, offers and images, in no particular order.</summary>
    Task<IReadOnlyList<Product>> ListByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct);
    Task<Product?> FindAsync(int productId, CancellationToken ct);
    Task<IReadOnlyList<CategoryNode>> ListCategoryTreeAsync(CancellationToken ct);

    Task<IReadOnlyList<Category>> ListActiveCategoriesAsync(CancellationToken ct);
    /// <summary>Visible products per Category (direct members only).</summary>
    Task<IReadOnlyDictionary<int, int>> CountVisibleByCategoryAsync(CancellationToken ct);
    /// <summary>Active Brands with visible products (in the given Categories when not null).</summary>
    Task<IReadOnlyList<StorefrontBrandView>> ListBrandsAsync(IReadOnlyCollection<int>? categoryIds, CancellationToken ct);
}

/// <summary>The search index of the visible catalog, rebuilt every minute at most.</summary>
public interface ICatalogSearchSource
{
    Task<CatalogSearchIndex> GetIndexAsync(CancellationToken ct);
}
