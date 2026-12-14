using Ecommerce.API.Contracts;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/brands")]
[Authorize(Policy = "CurrentAdmin")]
public sealed class BrandsController(CatalogService catalog, IStringLocalizer<SharedResource> text) : ApplicationControllerBase(text)
{
    [EndpointSummary("List brands")]
    [EndpointDescription("Return non-deleted Brands, including inactive ones, optionally filtered by companyId and sorted by name and ID.")]
    [ProducesResponseType(typeof(BrandResponse[]), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int? companyId, CancellationToken ct) =>
        Ok(await catalog.ListBrandsAsync(companyId, ct));

    [EndpointSummary("Get a brand")]
    [EndpointDescription("Return one Brand for display or editing. Missing or deleted Brands return 404 brand_not_found.")]
    [ProducesResponseType(typeof(BrandResponse), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [HttpGet("{brandId:int}")]
    public async Task<IActionResult> Get(int brandId, CancellationToken ct)
    {
        var brand = await catalog.GetBrandAsync(brandId, ct);
        return brand is null ? FailureResponse(new(FailureKind.NotFound, "brand_not_found", "BrandNotFound")) : Ok(brand);
    }

    [EndpointSummary("Create a brand")]
    [EndpointDescription("Create one globally unique Brand and link it to a Company. Link an existing Brand with PUT /api/brands/{id}/companies/{companyId}.")]
    [ProducesResponseType(typeof(BrandResponse), 201)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpPost]
    public async Task<IActionResult> Create(BrandRequest request, CancellationToken ct)
    {
        var result = await catalog.CreateBrandAsync(Input(request), ct);
        return result.Error is { } error ? FailureResponse(error)
            : CreatedAtAction(nameof(Get), new { brandId = result.Value!.Id }, result.Value);
    }

    [EndpointSummary("Update a brand")]
    [EndpointDescription("Replace editable Brand fields and ensure the selected Company is linked. Other company links remain. Duplicate Brand names globally return 409.")]
    [ProducesResponseType(typeof(BrandResponse), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpPut("{brandId:int}")]
    public async Task<IActionResult> Update(int brandId, BrandRequest request, CancellationToken ct)
    {
        var result = await catalog.UpdateBrandAsync(brandId, Input(request), ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [EndpointSummary("Delete a brand")]
    [EndpointDescription("Soft-delete a Brand. Returns 409 brand_in_use while non-deleted Products reference it.")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpDelete("{brandId:int}")]
    public async Task<IActionResult> Delete(int brandId, CancellationToken ct)
    {
        var result = await catalog.DeleteBrandAsync(brandId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    [HttpPut("{brandId:int}/companies/{companyId:int}")]
    public async Task<IActionResult> LinkCompany(int brandId, int companyId, CancellationToken ct)
    {
        var result = await catalog.LinkBrandAsync(brandId, companyId, ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [HttpDelete("{brandId:int}/companies/{companyId:int}")]
    public async Task<IActionResult> UnlinkCompany(int brandId, int companyId, CancellationToken ct)
    {
        var result = await catalog.UnlinkBrandAsync(brandId, companyId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    private static BrandInput Input(BrandRequest x) => new(x.Name, x.CompanyId, x.LogoUrl, x.Description, x.IsActive);
}
