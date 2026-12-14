using Ecommerce.API.Contracts;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/products")]
[Authorize(Policy = "CurrentAdmin")]
public sealed class ProductsController(CatalogService catalog, IStringLocalizer<SharedResource> text) : ApplicationControllerBase(text)
{
    [EndpointSummary("List products")]
    [EndpointDescription("Return non-deleted Products, including inactive ones, sorted by name and ID. Optional categoryId filters direct membership only; search matches names while ignoring Arabic Alef variants and diacritics. Paginated with page (from 1) and pageSize (1-100, default 20); the X-Total-Count header has the number of matching Products. Bad paging returns 400 invalid_pagination.")]
    [ProducesResponseType(typeof(ProductResponse[]), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int? categoryId, [FromQuery] string? search,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (search is { Length: > 100 })
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["search"] = ["Search must be 100 characters or fewer."] }));
        if (Paging.Invalid(page, pageSize))
            return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
        var (items, total) = await catalog.ListProductsAsync(categoryId, search, page, pageSize, ct);
        Response.Headers["X-Total-Count"] = total.ToString();
        return Ok(items);
    }

    [EndpointSummary("Get a product")]
    [EndpointDescription("Return one Product's metadata. Missing or deleted Products return 404 product_not_found. Variant and image details are not included.")]
    [ProducesResponseType(typeof(ProductResponse), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [HttpGet("{productId:int}")]
    public async Task<IActionResult> Get(int productId, CancellationToken ct)
    {
        var product = await catalog.GetProductAsync(productId, ct);
        return product is null ? FailureResponse(new(FailureKind.NotFound, "product_not_found", "ProductNotFound")) : Ok(product);
    }

    [EndpointSummary("Create a product")]
    [EndpointDescription("Create a Product with an existing categoryId and optional brandId. Slug must be unique. Company sale prices and stock belong to CompanyVariantOffers.")]
    [ProducesResponseType(typeof(ProductResponse), 201)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpPost]
    public async Task<IActionResult> Create(ProductRequest request, CancellationToken ct)
    {
        var result = await catalog.CreateProductAsync(Input(request), ct);
        return result.Error is { } error ? FailureResponse(error)
            : CreatedAtAction(nameof(Get), new { productId = result.Value!.Id }, result.Value);
    }

    [EndpointSummary("Update a product")]
    [EndpointDescription("Replace editable Product fields. Changing categoryId or brandId moves the Product. Missing relationships return 400; duplicate slugs return 409.")]
    [ProducesResponseType(typeof(ProductResponse), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpPut("{productId:int}")]
    public async Task<IActionResult> Update(int productId, ProductRequest request, CancellationToken ct)
    {
        var result = await catalog.UpdateProductAsync(productId, Input(request), ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [EndpointSummary("Delete a product")]
    [EndpointDescription("Soft-delete a Product. Returns 409 product_in_use if non-deleted Variants or images reference it.")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpDelete("{productId:int}")]
    public async Task<IActionResult> Delete(int productId, CancellationToken ct)
    {
        var result = await catalog.DeleteProductAsync(productId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    [EndpointSummary("Publish a product")]
    [EndpointDescription("Show the product to Customers. It still appears only while it has an active Company offer. Ready means: the product, its Category and its Brand (when present) are active, and it has at least one active variant. Otherwise 409 {code: product_not_ready} with one errors[] entry per missing step. Publishing an already published product changes nothing. New products start unpublished.")]
    [ProducesResponseType(typeof(ProductResponse), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    [HttpPost("{productId:int}/publish")]
    public async Task<IActionResult> Publish(int productId, CancellationToken ct)
    {
        var result = await catalog.PublishProductAsync(productId, ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [EndpointSummary("Unpublish a product")]
    [EndpointDescription("Hide the product from Customers. Its cart lines become unavailable (isAvailable: false); past orders do not change. Repeating it changes nothing.")]
    [ProducesResponseType(typeof(ProductResponse), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [HttpPost("{productId:int}/unpublish")]
    public async Task<IActionResult> Unpublish(int productId, CancellationToken ct)
    {
        var result = await catalog.UnpublishProductAsync(productId, ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [EndpointSummary("List product images")]
    [EndpointDescription("The product's images, main image first, then by sortOrder. productVariantId is null for general product images.")]
    [ProducesResponseType(typeof(ProductImageView[]), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [HttpGet("{productId:int}/images")]
    public async Task<IActionResult> ListImages(int productId, CancellationToken ct)
    {
        var result = await catalog.ListProductImagesAsync(productId, ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [EndpointSummary("Upload a product image")]
    [EndpointDescription("Send multipart/form-data with the image in the field \"file\" (JPEG, PNG or WebP, up to 5 MB) and optional fields altText, productVariantId, sortOrder, isMain. The file is saved on the API server under a new random name, and its address is stored and returned in url (for example /uploads/products/5/3f2a….jpg: show it with the API base address in front). Send productVariantId to show it only for that variant (e.g. the black color). The product's first image becomes main automatically; isMain: true moves the main image. Errors: 400 image_required, 400 image_too_large, 400 invalid_image_type (checked from the file's content, not its name), 400 invalid_image_variant.")]
    [ProducesResponseType(typeof(ProductImageView), 201)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [HttpPost("{productId:int}/images")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(UploadLimitBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = UploadLimitBytes)]
    public async Task<IActionResult> AddImage(int productId, [FromForm] ProductImageUploadRequest request, CancellationToken ct)
    {
        var file = request.File;
        if (file is null || file.Length == 0)
            return FailureResponse(new(FailureKind.Invalid, "image_required", "ImageRequired"));
        if (file.Length > ImageFiles.MaxBytes)
            return FailureResponse(new(FailureKind.Invalid, "image_too_large", "ImageTooLarge"));
        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, ct);
        var result = await catalog.AddProductImageAsync(productId, buffer.ToArray(),
            new(request.AltText, request.ProductVariantId, request.SortOrder, request.IsMain), ct);
        return result.Error is { } error ? FailureResponse(error) : StatusCode(201, result.Value);
    }

    /// <summary>The 5 MB image plus room for the other form fields.</summary>
    private const long UploadLimitBytes = ImageFiles.MaxBytes + 64 * 1024;

    [EndpointSummary("Replace a product image")]
    [EndpointDescription("JSON. PUT replaces altText, productVariantId and sortOrder; the file stays the same (to change it, upload a new image and delete this one). isMain: true makes it the main image; isMain: false on the current main image keeps it main (make another image main instead).")]
    [ProducesResponseType(typeof(ProductImageView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [HttpPut("{productId:int}/images/{imageId:guid}")]
    public async Task<IActionResult> UpdateImage(int productId, Guid imageId, ProductImageRequest request, CancellationToken ct)
    {
        var result = await catalog.UpdateProductImageAsync(productId, imageId, ImageInput(request), ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [EndpointSummary("Delete a product image")]
    [EndpointDescription("Remove an image; an uploaded file is also deleted from the server. When it was the main image, the next image by sortOrder becomes main.")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [HttpDelete("{productId:int}/images/{imageId:guid}")]
    public async Task<IActionResult> DeleteImage(int productId, Guid imageId, CancellationToken ct)
    {
        var result = await catalog.DeleteProductImageAsync(productId, imageId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    private static ProductImageInput ImageInput(ProductImageRequest x) =>
        new(x.AltText, x.ProductVariantId, x.SortOrder, x.IsMain);

    private static ProductInput Input(ProductRequest x) =>
        new(x.Name, x.Slug, x.ShortDescription, x.Description, x.BrandId, x.CategoryId, x.IsActive, x.IsFeatured);
}
