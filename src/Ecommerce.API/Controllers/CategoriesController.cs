using Ecommerce.API.Contracts;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/categories")]
[Authorize(Policy = "CurrentAdmin")]
public sealed class CategoriesController(CatalogService catalog, IStringLocalizer<SharedResource> text) : ApplicationControllerBase(text)
{
    [EndpointSummary("List categories")]
    [EndpointDescription("Return a flat array of non-deleted Categories, including inactive ones, sorted by name and ID. Optional search matches names while ignoring Arabic Alef variants and diacritics. Build the hierarchy from parentCategoryId.")]
    [ProducesResponseType(typeof(CategoryResponse[]), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, CancellationToken ct)
    {
        if (search is { Length: > 100 })
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["search"] = ["Search must be 100 characters or fewer."] }));
        return Ok(await catalog.ListCategoriesAsync(search, ct));
    }

    [EndpointSummary("Get a category")]
    [EndpointDescription("Return one Category for display or editing. Missing or deleted Categories return 404 category_not_found.")]
    [ProducesResponseType(typeof(CategoryResponse), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [HttpGet("{categoryId:int}")]
    public async Task<IActionResult> Get(int categoryId, CancellationToken ct)
    {
        var category = await catalog.GetCategoryAsync(categoryId, ct);
        return category is null ? FailureResponse(new(FailureKind.NotFound, "category_not_found", "CategoryNotFound")) : Ok(category);
    }

    [EndpointSummary("Create a category")]
    [EndpointDescription("Create a root Category with parentCategoryId=null or a child under an existing Category. Slug must be unique; invalid parents or cycles return 400.")]
    [ProducesResponseType(typeof(CategoryResponse), 201)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpPost]
    public async Task<IActionResult> Create(CategoryRequest request, CancellationToken ct)
    {
        var result = await catalog.CreateCategoryAsync(Input(request), ct);
        return result.Error is { } error ? FailureResponse(error)
            : CreatedAtAction(nameof(Get), new { categoryId = result.Value!.Id }, result.Value);
    }

    [EndpointSummary("Update a category")]
    [EndpointDescription("Replace editable Category fields, including parentCategoryId and isActive. Self-parenting or cycles return 400; duplicate slugs return 409.")]
    [ProducesResponseType(typeof(CategoryResponse), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpPut("{categoryId:int}")]
    public async Task<IActionResult> Update(int categoryId, CategoryRequest request, CancellationToken ct)
    {
        var result = await catalog.UpdateCategoryAsync(categoryId, Input(request), ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [EndpointSummary("Delete a category")]
    [EndpointDescription("Soft-delete a Category. Returns 409 category_in_use if non-deleted subcategories or Products reference it.")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpDelete("{categoryId:int}")]
    public async Task<IActionResult> Delete(int categoryId, CancellationToken ct)
    {
        var result = await catalog.DeleteCategoryAsync(categoryId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    private static CategoryInput Input(CategoryRequest x) =>
        new(x.Name, x.Slug, x.Description, x.ImageUrl, x.ParentCategoryId, x.IsActive);
}
