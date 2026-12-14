using Ecommerce.API.Contracts;
using Ecommerce.Application.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/companies")]
[Authorize(Policy = "CurrentAdmin")]
public sealed class CompaniesController(CatalogService catalog, IStringLocalizer<SharedResource> text) : ApplicationControllerBase(text)
{
    [EndpointSummary("List companies")]
    [EndpointDescription("Return all non-deleted Companies, including inactive ones, sorted by name and ID. Use an ID as companyId when creating a Brand.")]
    [ProducesResponseType(typeof(CompanyResponse[]), 200)]
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await catalog.ListCompaniesAsync(ct));

    [EndpointSummary("Get a company")]
    [EndpointDescription("Return one Company for display or editing. Missing or deleted Companies return 404.")]
    [ProducesResponseType(typeof(CompanyResponse), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [HttpGet("{companyId:int}")]
    public async Task<IActionResult> Get(int companyId, CancellationToken ct)
    {
        var company = await catalog.GetCompanyAsync(companyId, ct);
        return company is null
            ? FailureResponse(new(Ecommerce.Application.Common.FailureKind.NotFound, "company_not_found", "CompanyNotFound"))
            : Ok(company);
    }

    [EndpointSummary("Create a company")]
    [EndpointDescription("Create a Company before adding Brands. Name must be unique among non-deleted Companies. Returns 201 and a Location header.")]
    [ProducesResponseType(typeof(CompanyResponse), 201)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpPost]
    public async Task<IActionResult> Create(CompanyRequest request, CancellationToken ct)
    {
        var result = await catalog.CreateCompanyAsync(Input(request), ct);
        return result.Error is { } error ? FailureResponse(error)
            : CreatedAtAction(nameof(Get), new { companyId = result.Value!.Id }, result.Value);
    }

    [EndpointSummary("Update a company")]
    [EndpointDescription("Replace editable Company fields. Send the full desired body. Changing isActive does not delete related Brands.")]
    [ProducesResponseType(typeof(CompanyResponse), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpPut("{companyId:int}")]
    public async Task<IActionResult> Update(int companyId, CompanyRequest request, CancellationToken ct)
    {
        var result = await catalog.UpdateCompanyAsync(companyId, Input(request), ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [EndpointSummary("Delete a company")]
    [EndpointDescription("Soft-delete a Company. Returns 409 company_in_use when non-deleted Brands still reference it.")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpDelete("{companyId:int}")]
    public async Task<IActionResult> Delete(int companyId, CancellationToken ct)
    {
        var result = await catalog.DeleteCompanyAsync(companyId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    private static CompanyInput Input(CompanyRequest x) => new(x.Name, x.LogoUrl, x.Description, x.Website, x.IsActive, x.PreparationDays);
}
