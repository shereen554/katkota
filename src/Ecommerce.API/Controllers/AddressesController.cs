using Ecommerce.API.Contracts;
using Ecommerce.Application.Customers;
using Ecommerce.Application.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

/// <summary>The signed-in Customer's own saved addresses.</summary>
[ApiController]
[Route("api/addresses")]
[Authorize(Policy = "CurrentCustomer")]
public sealed class AddressesController(AddressService addresses, AccountService accounts,
    IStringLocalizer<SharedResource> text) : ApplicationControllerBase(text)
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) =>
        await accounts.CurrentCustomerIdAsync(User) is { } userId ? Ok(await addresses.ListAsync(userId, ct)) : Forbid();

    [HttpGet("{addressId:guid}")]
    public async Task<IActionResult> Get(Guid addressId, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        var result = await addresses.GetAsync(userId, addressId, ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [HttpPost]
    public async Task<IActionResult> Create(AddressRequest request, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        var result = await addresses.CreateAsync(userId, Input(request), ct);
        return result.Error is { } error
            ? FailureResponse(error)
            : CreatedAtAction(nameof(Get), new { addressId = result.Value!.Id }, result.Value);
    }

    [HttpPut("{addressId:guid}")]
    public async Task<IActionResult> Update(Guid addressId, AddressRequest request, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        var result = await addresses.UpdateAsync(userId, addressId, Input(request), ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [HttpDelete("{addressId:guid}")]
    public async Task<IActionResult> Delete(Guid addressId, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        var result = await addresses.DeleteAsync(userId, addressId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    private static AddressInput Input(AddressRequest x) => new(x.Title, x.FullName, x.Phone, x.Country, x.City,
        x.Area, x.Street, x.Building, x.Floor, x.Apartment, x.IsDefault, x.DeliveryZoneId);
}
