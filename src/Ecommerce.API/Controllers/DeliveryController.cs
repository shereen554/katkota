using Ecommerce.API.Contracts;
using Ecommerce.Application.Common;
using Ecommerce.Application.Delivery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

/// <summary>Delivery options the storefront shows: governorates with fees and the free-delivery threshold.</summary>
[ApiController]
[AllowAnonymous]
[Route("api/delivery")]
public sealed class DeliveryController(DeliveryService delivery) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Delivery fees by governorate")]
    [EndpointDescription("Active governorates (id, name, fee) for the address form, and freeDeliveryThreshold (null = no free delivery). Use the id as deliveryZoneId when saving an address.")]
    [ProducesResponseType(typeof(DeliveryOptionsView), 200)]
    public async Task<IActionResult> Get(CancellationToken ct) => Ok(await delivery.OptionsAsync(ct));
}

/// <summary>Admin management of delivery fees for regular Orders.</summary>
[ApiController]
[Authorize(Policy = "CurrentAdmin")]
public sealed class AdminDeliveryController(DeliveryService delivery, IStringLocalizer<SharedResource> text)
    : ApplicationControllerBase(text)
{
    [HttpGet("api/admin/delivery-zones")]
    [EndpointSummary("List governorates and fees")]
    [ProducesResponseType(typeof(DeliveryZoneView[]), 200)]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await delivery.ListZonesAsync(ct));

    [HttpGet("api/admin/delivery-zones/{zoneId:int}")]
    [EndpointSummary("Get a governorate")]
    [ProducesResponseType(typeof(DeliveryZoneView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    public async Task<IActionResult> Get(int zoneId, CancellationToken ct) => Respond(await delivery.GetZoneAsync(zoneId, ct));

    [HttpPost("api/admin/delivery-zones")]
    [EndpointSummary("Add a governorate with its delivery fee")]
    [EndpointDescription("Errors: 400 invalid_delivery_zone, 409 duplicate_delivery_zone.")]
    [ProducesResponseType(typeof(DeliveryZoneView), 201)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Create(DeliveryZoneRequest x, CancellationToken ct)
    {
        var result = await delivery.CreateZoneAsync(new(x.Name, x.Fee!.Value, x.IsActive), ct);
        return result.Error is { } error
            ? FailureResponse(error)
            : CreatedAtAction(nameof(Get), new { zoneId = result.Value!.Id }, result.Value);
    }

    [HttpPut("api/admin/delivery-zones/{zoneId:int}")]
    [EndpointSummary("Change a governorate's name, fee or status")]
    [EndpointDescription("New fees apply to new Orders only; placed Orders keep their fee.")]
    [ProducesResponseType(typeof(DeliveryZoneView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Update(int zoneId, DeliveryZoneRequest x, CancellationToken ct) =>
        Respond(await delivery.UpdateZoneAsync(zoneId, new(x.Name, x.Fee!.Value, x.IsActive), ct));

    [HttpDelete("api/admin/delivery-zones/{zoneId:int}")]
    [EndpointSummary("Delete a governorate")]
    [EndpointDescription("Addresses that used it must choose another governorate before checkout. To stop delivering temporarily, set isActive false instead.")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    public async Task<IActionResult> Delete(int zoneId, CancellationToken ct)
    {
        var result = await delivery.DeleteZoneAsync(zoneId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    [HttpGet("api/admin/delivery-settings")]
    [EndpointSummary("Get the free-delivery threshold")]
    [ProducesResponseType(typeof(DeliverySettingsView), 200)]
    public async Task<IActionResult> GetSettings(CancellationToken ct) => Ok(await delivery.GetSettingsAsync(ct));

    [HttpPut("api/admin/delivery-settings")]
    [EndpointSummary("Set or switch off the free-delivery threshold")]
    [EndpointDescription("freeDeliveryThreshold: Orders whose items total reaches it get free delivery. null switches it off. Applies to new Orders only.")]
    [ProducesResponseType(typeof(DeliverySettingsView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    public async Task<IActionResult> UpdateSettings(DeliverySettingsRequest x, CancellationToken ct) =>
        Respond(await delivery.UpdateSettingsAsync(x.FreeDeliveryThreshold, ct));

    private IActionResult Respond<T>(Outcome<T> result) => result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
}
