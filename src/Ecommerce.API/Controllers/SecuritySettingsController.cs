using Ecommerce.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

/// <summary>Admin-managed request limits (login throttling and rate limits).</summary>
[ApiController]
[Route("api/admin/security/rate-limits")]
[Authorize(Policy = "CurrentAdmin")]
public sealed class SecuritySettingsController(RateLimitSettingsService limits, IStringLocalizer<SharedResource> text)
    : ApplicationControllerBase(text)
{
    [HttpGet]
    [EndpointSummary("Get the request limits")]
    [ProducesResponseType(typeof(RateLimitSettingsView), 200)]
    public async Task<IActionResult> Get(CancellationToken ct) => Ok(await limits.GetAsync(ct));

    [HttpPut]
    [EndpointSummary("Change the request limits")]
    [EndpointDescription("loginMaxFailures wrong passwords for the same email from the same device within loginWindowMinutes block login for loginBlockMinutes. registerPerHour (per device), chatMessagesPerMinute (per user) and refreshPerMinute (per device) limit those endpoints; over the limit returns 429. Changes apply immediately. Ranges: loginMaxFailures 1-100, minutes 1-1440, others 1-10000.")]
    [ProducesResponseType(typeof(RateLimitSettingsView), 200)]
    [ProducesResponseType(typeof(Contracts.ApiErrorResponse), 400)]
    public async Task<IActionResult> Update(RateLimitSettingsView request, CancellationToken ct)
    {
        var result = await limits.UpdateAsync(request, ct);
        return result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
    }
}
