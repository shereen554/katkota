using Ecommerce.Domain.Catalog;

namespace Ecommerce.Application.Catalog;

public sealed class StorefrontService(IStorefrontStore store, ICatalogSearchSource search, TimeProvider clock)
{
    public async Task<StorefrontPage> ListAsync(StorefrontFilter filter, int page, int pageSize, CancellationToken ct)
    {
        IReadOnlyCollection<int>? categoryIds = null;
        if (filter.CategoryId is { } categoryId)
            categoryIds = WithDescendants(categoryId, await store.ListCategoryTreeAsync(ct));
        var now = Now();
        var query = new StorefrontQuery(filter.CompanyId, filter.BrandId, categoryIds, filter.MinPrice, filter.MaxPrice,
            filter.Featured);
        var skip = (page - 1) * pageSize;

        IReadOnlyList<int> ids;
        int total;
        string? didYouMean = null;
        if (string.IsNullOrWhiteSpace(filter.Search))
        {
            var sort = filter.Sort is null or StorefrontSort.Relevance ? StorefrontSort.Name : filter.Sort.Value;
            (total, ids) = await store.PageAsync(query, sort, now, skip, pageSize, ct);
        }
        else
        {
            var result = (await search.GetIndexAsync(ct)).Search(filter.Search);
            didYouMean = result.DidYouMean;
            if (result.Hits.Count == 0) return new([], 0, null);
            var scores = result.Hits.ToDictionary(x => x.ProductId, x => x.Score);
            // The database re-checks visibility and applies the other filters to the search matches.
            var candidates = await store.CandidatesAsync(query with { ProductIds = scores.Keys }, now, ct);
            IEnumerable<StorefrontCandidate> ordered = (filter.Sort ?? StorefrontSort.Relevance) switch
            {
                StorefrontSort.Name => candidates.OrderBy(x => x.Name).ThenBy(x => x.Id),
                StorefrontSort.PriceAsc => candidates.OrderBy(x => x.StartingPrice).ThenBy(x => x.Name),
                StorefrontSort.PriceDesc => candidates.OrderByDescending(x => x.StartingPrice).ThenBy(x => x.Name),
                StorefrontSort.Newest => candidates.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id),
                _ => candidates.OrderByDescending(x => scores[x.Id]).ThenBy(x => x.Name)
            };
            total = candidates.Count;
            ids = ordered.Skip(skip).Take(pageSize).Select(x => x.Id).ToArray();
        }

        return new(await ViewsInOrderAsync(ids, now, ct), total, didYouMean);
    }

    public async Task<StorefrontProductView?> GetAsync(int id, CancellationToken ct) =>
        (await store.FindAsync(id, ct)) is { } product ? View(product, Now()) : null;

    /// <summary>Autocomplete: best products, plus matching Categories and Brands, and a corrected text.</summary>
    public async Task<SearchSuggestionsView> SuggestAsync(string text, int take, CancellationToken ct)
    {
        var index = await search.GetIndexAsync(ct);
        var result = index.Search(text);
        var ids = result.Hits.Take(take * 2).Select(x => x.ProductId).ToArray(); // extra in case some were hidden since
        var products = (await ViewsInOrderAsync(ids, Now(), ct)).Take(take)
            .Select(p => new SuggestedProductView(p.Id, p.Name, p.Slug, p.BrandName, p.CategoryName, p.StartingPrice,
                p.StartingOriginalPrice, p.MainImageUrl)).ToArray();
        var facetText = result.DidYouMean ?? text;
        return new(text.Trim(), result.DidYouMean, products,
            index.MatchCategories(facetText, 5).Select(x => new SuggestedFacetView(x.Id, x.Name)).ToArray(),
            index.MatchBrands(facetText, 5).Select(x => new SuggestedFacetView(x.Id, x.Name)).ToArray());
    }

    /// <summary>Active Categories (flat; build the tree from parentCategoryId) with visible product counts.</summary>
    public async Task<IReadOnlyList<StorefrontCategoryView>> ListCategoriesAsync(CancellationToken ct)
    {
        var categories = await store.ListActiveCategoriesAsync(ct);
        var direct = await store.CountVisibleByCategoryAsync(ct);
        var tree = await store.ListCategoryTreeAsync(ct);
        return categories.Select(c => new StorefrontCategoryView(c.Id, c.Name, c.Slug, c.ImageUrl, c.ParentCategoryId,
                WithDescendants(c.Id, tree).Sum(id => direct.GetValueOrDefault(id))))
            .OrderBy(c => c.Name).ToArray();
    }

    /// <summary>Active Brands with visible products; with categoryId, only Brands in that Category and below it.</summary>
    public async Task<IReadOnlyList<StorefrontBrandView>> ListBrandsAsync(int? categoryId, CancellationToken ct)
    {
        IReadOnlyCollection<int>? categoryIds = null;
        if (categoryId is { } id) categoryIds = WithDescendants(id, await store.ListCategoryTreeAsync(ct));
        return await store.ListBrandsAsync(categoryIds, ct);
    }

    private async Task<IReadOnlyList<StorefrontProductView>> ViewsInOrderAsync(IReadOnlyList<int> ids, DateTime now,
        CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        var byId = (await store.ListByIdsAsync(ids, ct)).ToDictionary(x => x.Id);
        return ids.Where(byId.ContainsKey).Select(id => View(byId[id], now)).ToArray();
    }

    private DateTime Now() => clock.GetUtcNow().UtcDateTime;

    /// <summary>The Category filter includes every Category below the selected one (Notion section 5).</summary>
    public static IReadOnlyCollection<int> WithDescendants(int categoryId, IReadOnlyList<CategoryNode> tree)
    {
        var children = tree.Where(x => x.ParentCategoryId is not null)
            .ToLookup(x => x.ParentCategoryId!.Value, x => x.Id);
        var result = new HashSet<int> { categoryId };
        var pending = new Queue<int>([categoryId]);
        while (pending.TryDequeue(out var current))
            foreach (var child in children[current])
                if (result.Add(child)) pending.Enqueue(child);
        return result;
    }

    private static StorefrontProductView View(Product product, DateTime now)
    {
        var variants = product.Variants
            .Where(v => v.IsActive && v.CompanyOffers.Any(o => o.IsActive && o.Company.IsActive))
            .OrderBy(v => v.Sku).Select(v => new StorefrontVariantView(v.Id, v.Sku,
                v.AttributeValues.OrderBy(a => a.AttributeValue.AttributeDefinition.Name)
                    .Select(a => new VariantOptionView(a.AttributeValue.AttributeDefinitionId,
                        a.AttributeValue.AttributeDefinition.Name, a.AttributeValueId,
                        a.AttributeValue.Value)).ToArray(),
                v.CompanyOffers.Where(o => o.IsActive && o.Company.IsActive)
                    .Select(o => OfferView(o, now))
                    .OrderBy(o => o.Price).ThenBy(o => o.CompanyName).ToArray())).ToArray();

        // "Starts from": the lowest price to pay; on a tie prefer the offer that shows a discount.
        var cheapest = variants.SelectMany(v => v.Offers)
            .OrderBy(o => o.Price).ThenByDescending(o => o.DiscountPercent ?? 0).FirstOrDefault();

        // Images of hidden variants are left out.
        var visibleVariantIds = variants.Select(v => v.Id).ToHashSet();
        var images = product.Images
            .Where(i => i.ProductVariantId is null || visibleVariantIds.Contains(i.ProductVariantId.Value))
            .OrderByDescending(i => i.IsMain).ThenBy(i => i.SortOrder).ThenBy(i => i.CreatedAt)
            .Select(i => new StorefrontImageView(i.Id, i.ImageUrl, i.AltText, i.ProductVariantId, i.IsMain)).ToArray();

        return new(product.Id, product.Name, product.Slug, product.ShortDescription, product.Description,
            product.CategoryId, product.Category.Name, product.BrandId, product.Brand?.Name,
            cheapest?.Price ?? 0, cheapest?.OriginalPrice, cheapest?.DiscountPercent, variants,
            product.IsFeatured, images.FirstOrDefault(i => i.IsMain)?.Url ?? images.FirstOrDefault()?.Url, images,
            variants.SelectMany(v => v.Offers).Any(o => o.StockQuantity > 0));
    }

    private static StorefrontOfferView OfferView(CompanyVariantOffer o, DateTime now)
    {
        var discounted = o.HasActiveDiscount(now);
        return new(o.CompanyId, o.Company.Name, o.EffectivePrice(now), o.StockQuantity,
            discounted ? o.Price : null, o.DiscountPercent(now), discounted ? o.DiscountEndsAt : null);
    }
}
