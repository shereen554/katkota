using Ecommerce.API.Contracts;
using Ecommerce.Application.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/companies/{companyId:int}/brands")]
[Authorize(Policy = "CurrentCompany")]
public sealed class CompanyBrandsController(CatalogService catalog, IStringLocalizer<SharedResource> text)
    : ApplicationControllerBase(text)
{
    [HttpGet]
    public async Task<IActionResult> List(int companyId, CancellationToken ct) =>
        Ok(await catalog.ListBrandsAsync(companyId, ct));

    [HttpPost]
    public async Task<IActionResult> CreateOrLink(int companyId, CompanyBrandRequest request, CancellationToken ct)
    {
        var result = await catalog.CreateOrLinkBrandAsync(
            new(request.Name, companyId, request.LogoUrl, request.Description, request.IsActive), ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [HttpPut("{brandId:int}")]
    public async Task<IActionResult> Link(int companyId, int brandId, CancellationToken ct)
    {
        var result = await catalog.LinkBrandAsync(brandId, companyId, ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [HttpDelete("{brandId:int}")]
    public async Task<IActionResult> Unlink(int companyId, int brandId, CancellationToken ct)
    {
        var result = await catalog.UnlinkBrandAsync(brandId, companyId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }
}
