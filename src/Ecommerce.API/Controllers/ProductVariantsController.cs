using Ecommerce.API.Contracts;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

[ApiController]
[Route("api/products/{productId:int}/variants")]
[Authorize(Policy = "CurrentAdmin")]
public sealed class ProductVariantsController(ProductOptionsService options, IStringLocalizer<SharedResource> text)
    : ApplicationControllerBase(text)
{
    [EndpointSummary("List product variants")]
    [EndpointDescription("List the variants and option values for one product.")]
    [ProducesResponseType(typeof(VariantView[]), 200)]
    [HttpGet]
    public async Task<IActionResult> List(int productId, CancellationToken ct)
    {
        var result = await options.ListVariantsAsync(productId, ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [EndpointSummary("Get a product variant")]
    [EndpointDescription("Get one variant with its SKU, price, stock, and options.")]
    [ProducesResponseType(typeof(VariantView), 200)]
    [HttpGet("{variantId:guid}")]
    public async Task<IActionResult> Get(int productId, Guid variantId, CancellationToken ct) =>
        await options.GetVariantAsync(productId, variantId, ct) is { } value ? Ok(value) :
        FailureResponse(new(FailureKind.NotFound, "variant_not_found", "VariantNotFound"));

    [EndpointSummary("Create a product variant")]
    [EndpointDescription("Create a variant with a unique SKU and option combination. An empty attributeValueIds array is allowed for a simple product.")]
    [ProducesResponseType(typeof(VariantView), 201)]
    [HttpPost]
    public async Task<IActionResult> Create(int productId, VariantRequest request, CancellationToken ct)
    {
        var result = await options.CreateVariantAsync(productId, Input(request), ct);
        return result.Error is { } error ? FailureResponse(error) :
            CreatedAtAction(nameof(Get), new { productId, variantId = result.Value!.Id }, result.Value);
    }

    [EndpointSummary("Update a product variant")]
    [EndpointDescription("Replace SKU, price, stock, active state, and selected option values.")]
    [ProducesResponseType(typeof(VariantView), 200)]
    [HttpPut("{variantId:guid}")]
    public async Task<IActionResult> Update(int productId, Guid variantId, VariantRequest request, CancellationToken ct)
    {
        var result = await options.UpdateVariantAsync(productId, variantId, Input(request), ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [EndpointSummary("Delete a product variant")]
    [EndpointDescription("Soft-delete a variant if no cart item, order item, or image references it.")]
    [ProducesResponseType(204)]
    [HttpDelete("{variantId:guid}")]
    public async Task<IActionResult> Delete(int productId, Guid variantId, CancellationToken ct)
    {
        var result = await options.DeleteVariantAsync(productId, variantId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    private static VariantInput Input(VariantRequest x) =>
        new(x.Sku, x.Barcode, x.IsActive, x.AttributeValueIds);
}
