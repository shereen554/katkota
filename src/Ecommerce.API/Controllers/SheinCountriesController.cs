using Ecommerce.API.Contracts;
using Ecommerce.Application.SheinRequests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

/// <summary>Active SHEIN countries for Customers to choose from when submitting a request.</summary>
[ApiController]
[AllowAnonymous]
[Route("api/shein/countries")]
public sealed class SheinCountriesController(SheinCountriesService countries) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("SHEIN countries a Customer can request from")]
    [EndpointDescription("Active countries only, with their currency. Exchange rates are not shown to Customers.")]
    [ProducesResponseType(typeof(SheinCountryPublicView[]), 200)]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await countries.ListActiveAsync(ct));
}

/// <summary>Admin management of SHEIN countries, currencies and current exchange rates.</summary>
[ApiController]
[Route("api/admin/shein/countries")]
[Authorize(Policy = "CurrentAdmin")]
public sealed class AdminSheinCountriesController(SheinCountriesService countries, IStringLocalizer<SharedResource> text)
    : ApplicationControllerBase(text)
{
    [HttpGet]
    [EndpointSummary("List SHEIN countries (with rates)")]
    [ProducesResponseType(typeof(SheinCountryView[]), 200)]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await countries.ListAsync(ct));

    [HttpGet("{countryId:int}")]
    [EndpointSummary("Get a SHEIN country")]
    [ProducesResponseType(typeof(SheinCountryView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    public async Task<IActionResult> Get(int countryId, CancellationToken ct)
    {
        var result = await countries.GetAsync(countryId, ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    [HttpPost]
    [EndpointSummary("Add a SHEIN country")]
    [EndpointDescription("Name (unique), 3-letter currency code and current exchange rate in local currency. Errors: 400 invalid_shein_country, 409 duplicate_shein_country.")]
    [ProducesResponseType(typeof(SheinCountryView), 201)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Create(SheinCountryRequest request, CancellationToken ct)
    {
        var result = await countries.CreateAsync(Input(request), ct);
        return result.Error is { } error
            ? FailureResponse(error)
            : CreatedAtAction(nameof(Get), new { countryId = result.Value!.Id }, result.Value);
    }

    [HttpPut("{countryId:int}")]
    [EndpointSummary("Update a SHEIN country or its exchange rate")]
    [EndpointDescription("Changing the rate affects new quotes and new batches only; existing quotes and batches keep their rate.")]
    [ProducesResponseType(typeof(SheinCountryView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Update(int countryId, SheinCountryRequest request, CancellationToken ct)
    {
        var result = await countries.UpdateAsync(countryId, Input(request), ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }

    private static SheinCountryInput Input(SheinCountryRequest x) =>
        new(x.Name, x.CurrencyCode, x.ExchangeRate ?? 0, x.IsActive);
}
