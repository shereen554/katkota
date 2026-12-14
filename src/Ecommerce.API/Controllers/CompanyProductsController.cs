using Ecommerce.API.Contracts;
using Ecommerce.Application.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/companies/{companyId:int}/products")]
[Authorize(Policy = "CurrentCompany")]
public sealed class CompanyProductsController(CompanyOffersService offers) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Products and variants this Company can offer")]
    [EndpointDescription("Every non-deleted product the Company may sell: products without a Brand, and products whose Brand is linked to this Company. Each variant carries the Company's own offer (price, stock, discount) or offer: null when the Company does not sell it yet. Use the product id and variant id with PUT /api/companies/{companyId}/products/{productId}/offers/{variantId}. Other Companies' offers are never shown. Inactive products and variants are included with isActive: false.\n\n" +
        "Sorted by name; paginated with page (from 1) and pageSize (1-100, default 20).\n\n" +
        "**Filters** (optional; several must all match):\n" +
        "- search: part of the product name (Arabic-insensitive) or of a variant SKU.\n" +
        "- categoryId: this Category and every Category below it.\n" +
        "- brandId: products of this Brand.\n" +
        "- hasOffer: true = products where the Company has at least one offer; false = products where it has none.\n\n" +
        "Zero or negative IDs return 400 {code: invalid_filter}; bad paging returns 400 {code: invalid_pagination}. The Admin can call this for any active Company.")]
    [ProducesResponseType(typeof(CompanyCatalogProductView[]), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    public async Task<IActionResult> List(int companyId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null, [FromQuery] int? categoryId = null, [FromQuery] int? brandId = null,
        [FromQuery] bool? hasOffer = null, CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue)
            return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
        if (categoryId <= 0 || brandId <= 0)
            return Errors.ApiErrors.Result(HttpContext, 400, "invalid_filter", "InvalidFilter");
        return Ok(await offers.ListCatalogAsync(companyId,
            new(search?.Trim(), categoryId, brandId, hasOffer), page, pageSize, ct));
    }
}
