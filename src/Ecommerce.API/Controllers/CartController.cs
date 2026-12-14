using Ecommerce.API.Contracts;
using Ecommerce.Application.Carts;
using Ecommerce.Application.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

/// <summary>The signed-in Customer's own cart. Each line is one Variant from one Company offer.</summary>
[ApiController]
[Route("api/cart")]
[Authorize(Policy = "CurrentCustomer")]
public sealed class CartController(CartService carts, AccountService accounts, IStringLocalizer<SharedResource> text)
    : ApplicationControllerBase(text)
{
    [HttpGet]
    [EndpointSummary("Get my cart")]
    [EndpointDescription("The signed-in Customer's cart. Prices are live: unitPrice includes an active Company discount, and originalUnitPrice/discountPercent are set only during a discount. Returns an empty cart (id null) when none exists.")]
    [ProducesResponseType(typeof(CartView), 200)]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        await accounts.CurrentCustomerIdAsync(User) is { } userId ? Ok(await carts.GetAsync(userId, ct)) : Forbid();

    [HttpPost("items")]
    [EndpointSummary("Add a variant from a Company to my cart")]
    [EndpointDescription("Send productVariantId and the companyId of the chosen offer (from the catalog). Adding the same variant from the same Company again increases its quantity. Errors: 400 invalid_quantity, 400 offer_unavailable, 409 insufficient_stock. Returns the whole cart.")]
    [ProducesResponseType(typeof(CartView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> AddItem(AddCartItemRequest request, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        var result = await carts.AddItemAsync(userId,
            new(request.ProductVariantId!.Value, request.CompanyId!.Value, request.Quantity), ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [HttpPut("items/{itemId:guid}")]
    [EndpointSummary("Change a cart line's quantity")]
    [EndpointDescription("Sets the quantity of one line (itemId from the cart). Errors: 400 invalid_quantity, 400 offer_unavailable, 404 cart_item_not_found, 409 insufficient_stock. Returns the whole cart.")]
    [ProducesResponseType(typeof(CartView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> UpdateItem(Guid itemId, UpdateCartItemRequest request, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        var result = await carts.UpdateQuantityAsync(userId, itemId, request.Quantity!.Value, ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [HttpDelete("items/{itemId:guid}")]
    [EndpointSummary("Remove a cart line")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    public async Task<IActionResult> RemoveItem(Guid itemId, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        var result = await carts.RemoveItemAsync(userId, itemId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    [HttpDelete]
    [EndpointSummary("Empty my cart")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Clear(CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        await carts.ClearAsync(userId, ct);
        return NoContent();
    }
}
