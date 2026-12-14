using Ecommerce.API.Contracts;
using Ecommerce.Application.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/storefront/products")]
public sealed class StorefrontProductsController(StorefrontService storefront) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Customer catalog: list and search products")]
    [EndpointDescription("Products a Customer can buy: published and active, with an active Category/Brand and at least one active Company offer. Paginated with page (from 1) and pageSize (1-100, default 20). The X-Total-Count header has the number of matching products on all pages.\n\n" +
        "**Smart search** (search): finds products by name, brand, SKU, category (and its parents), options such as color, and the short description. Ignores Arabic spelling differences (أ/ا, ة/ه, ى/ي, diacritics), accepts typos (samsnug → samsung), matches words while typing (sams → samsung), and fixes text typed with the wrong keyboard language (hdt,k → ايفون). When the text was corrected, the X-Did-You-Mean header holds the corrected text, URL-encoded (decodeURIComponent).\n\n" +
        "**Filters** (optional; several must all match): companyId (products this Company sells), brandId, categoryId (with every Category below it), minPrice / maxPrice (on the 'starts from' price), featured (true/false).\n\n" +
        "**sort**: relevance (default with search), name (default without search), price_asc, price_desc, newest.\n\n" +
        "Zero or negative IDs or prices return 400 {code: invalid_filter}; minPrice above maxPrice 400 invalid_price_range; an unknown sort 400 invalid_sort; bad paging 400 invalid_pagination.\n\n" +
        "**Prices**: show startingPrice as 'starts from'. When startingOriginalPrice is not null, show it struck through with startingDiscountPercent. **Images**: mainImageUrl for cards; images[] (main first) on the product page, where an image with variantId belongs to that variant.")]
    [ProducesResponseType(typeof(StorefrontProductView[]), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] int? companyId = null, [FromQuery] int? brandId = null, [FromQuery] int? categoryId = null,
        [FromQuery] string? search = null, [FromQuery] decimal? minPrice = null, [FromQuery] decimal? maxPrice = null,
        [FromQuery] string? sort = null, [FromQuery] bool? featured = null, CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue)
            return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
        if (companyId <= 0 || brandId <= 0 || categoryId <= 0 || minPrice < 0 || maxPrice < 0)
            return Errors.ApiErrors.Result(HttpContext, 400, "invalid_filter", "InvalidFilter");
        if (minPrice > maxPrice)
            return Errors.ApiErrors.Result(HttpContext, 400, "invalid_price_range", "InvalidPriceRange");
        if (search is { Length: > 100 })
            return Errors.ApiErrors.Result(HttpContext, 400, "invalid_search", "InvalidSearch");
        if (!TryParseSort(sort, out var parsedSort))
            return Errors.ApiErrors.Result(HttpContext, 400, "invalid_sort", "InvalidSort");

        var result = await storefront.ListAsync(
            new(companyId, brandId, categoryId, search, minPrice, maxPrice, parsedSort, featured), page, pageSize, ct);
        Response.Headers["X-Total-Count"] = result.Total.ToString();
        if (result.DidYouMean is { } corrected) Response.Headers["X-Did-You-Mean"] = Uri.EscapeDataString(corrected);
        return Ok(result.Items);
    }

    [HttpGet("{productId:int}")]
    [EndpointSummary("Customer catalog: product details")]
    [EndpointDescription("One visible product with its variants, options, images and every Company offer (cheapest first), with the same price/discount fields as the list. To add to the cart, send the chosen variant id and the offer's companyId to POST /api/cart/items. Hidden products (unpublished, inactive or without active offers) return 404 product_not_found.")]
    [ProducesResponseType(typeof(StorefrontProductView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    public async Task<IActionResult> Get(int productId, CancellationToken ct) =>
        await storefront.GetAsync(productId, ct) is { } product ? Ok(product) : Errors.ApiErrors.Result(HttpContext, 404, "product_not_found", "ProductNotFound");

    private static bool TryParseSort(string? value, out StorefrontSort? sort)
    {
        (var valid, sort) = value?.Trim().ToLowerInvariant() switch
        {
            null or "" => (true, (StorefrontSort?)null),
            "relevance" => (true, StorefrontSort.Relevance),
            "name" => (true, StorefrontSort.Name),
            "price_asc" => (true, StorefrontSort.PriceAsc),
            "price_desc" => (true, StorefrontSort.PriceDesc),
            "newest" => (true, StorefrontSort.Newest),
            _ => (false, null)
        };
        return valid;
    }
}

[ApiController]
[AllowAnonymous]
[Route("api/storefront")]
public sealed class StorefrontCatalogController(StorefrontService storefront) : ControllerBase
{
    [HttpGet("search/suggestions")]
    [EndpointSummary("Search box suggestions (autocomplete)")]
    [EndpointDescription("Call while the Customer types (debounce ~250 ms). Returns the best products (take, 1-10, default 5), matching Categories and Brands, and didYouMean: the corrected text when the search fixed typos or the keyboard language (show 'Did you mean …?'), otherwise null. Same smart matching as GET /api/storefront/products?search=. q is 1-100 characters; otherwise 400 invalid_search.")]
    [ProducesResponseType(typeof(SearchSuggestionsView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    public async Task<IActionResult> Suggestions([FromQuery] string? q, [FromQuery] int take = 5, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Length > 100)
            return Errors.ApiErrors.Result(HttpContext, 400, "invalid_search", "InvalidSearch");
        if (take is < 1 or > 10)
            return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
        return Ok(await storefront.SuggestAsync(q, take, ct));
    }

    [HttpGet("categories")]
    [EndpointSummary("Customer catalog: categories")]
    [EndpointDescription("Active Categories as a flat list sorted by name; build the tree from parentCategoryId (null = top level). productCount counts the products a Customer can buy in the Category and every Category below it; hide Categories with 0 if you like.")]
    [ProducesResponseType(typeof(StorefrontCategoryView[]), 200)]
    public async Task<IActionResult> Categories(CancellationToken ct) => Ok(await storefront.ListCategoriesAsync(ct));

    [HttpGet("brands")]
    [EndpointSummary("Customer catalog: brands")]
    [EndpointDescription("Active Brands that have products a Customer can buy, sorted by name, with productCount. With categoryId, only Brands in that Category and below it (for the Brand filter of a Category page). Zero or negative categoryId returns 400 invalid_filter.")]
    [ProducesResponseType(typeof(StorefrontBrandView[]), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    public async Task<IActionResult> Brands([FromQuery] int? categoryId = null, CancellationToken ct = default)
    {
        if (categoryId <= 0) return Errors.ApiErrors.Result(HttpContext, 400, "invalid_filter", "InvalidFilter");
        return Ok(await storefront.ListBrandsAsync(categoryId, ct));
    }
}
