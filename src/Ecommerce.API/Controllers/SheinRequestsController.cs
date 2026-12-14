using Ecommerce.API.Contracts;
using Ecommerce.Application.Identity;
using Ecommerce.Application.SheinRequests;
using Ecommerce.Domain.SheinRequests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

/// <summary>The signed-in Customer's own SHEIN requests.</summary>
[ApiController]
[Route("api/shein/requests")]
[Authorize(Policy = "CurrentCustomer")]
public sealed class SheinRequestsController(SheinRequestsService requests, AccountService accounts,
    IStringLocalizer<SharedResource> text) : ApplicationControllerBase(text)
{
    [HttpGet]
    [EndpointSummary("My SHEIN requests")]
    [EndpointDescription("Newest first; optional status filter; page (from 1) and pageSize (1-100, default 20). Customers never see SHEIN prices, exchange rates or batch costs.")]
    [ProducesResponseType(typeof(SheinCustomerRequestView[]), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    public async Task<IActionResult> List([FromQuery] SheinRequestStatus? status, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        if (Paging.Invalid(page, pageSize)) return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
        return Ok(await requests.ListMineAsync(userId, status, (page - 1) * pageSize, pageSize, ct));
    }

    [HttpGet("{requestId:int}")]
    [EndpointSummary("One of my SHEIN requests")]
    [ProducesResponseType(typeof(SheinCustomerRequestView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    public async Task<IActionResult> Get(int requestId, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        return Respond(await requests.GetMineAsync(userId, requestId, ct));
    }

    [HttpPost]
    [EndpointSummary("Submit a SHEIN request")]
    [EndpointDescription("Status starts as Submitted; the Admin then sends a quote. Errors: 400 invalid_shein_request, invalid_product_url, invalid_images (1-5 https links), shein_country_unavailable.")]
    [ProducesResponseType(typeof(SheinCustomerRequestView), 201)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    public async Task<IActionResult> Create(CreateSheinRequest x, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        var result = await requests.CreateAsync(userId, new(x.CountryId, x.ProductUrl, x.ImageUrls, x.Size, x.Color,
            x.Quantity, x.Notes, x.ContactName, x.ContactPhone), ct);
        return result.Error is { } error
            ? FailureResponse(error)
            : CreatedAtAction(nameof(Get), new { requestId = result.Value!.Id }, result.Value);
    }

    [HttpPost("{requestId:int}/accept")]
    [EndpointSummary("Accept the quote")]
    [EndpointDescription("Only while Quoted and before quoteExpiresAt. Copies the chosen saved address and moves to Confirmed; the Admin then records the deposit. Errors: 404 address_not_found, 409 invalid_status, 409 quote_expired.")]
    [ProducesResponseType(typeof(SheinCustomerRequestView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Accept(int requestId, AcceptSheinQuoteRequest x, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        return Respond(await requests.AcceptAsync(userId, requestId, x.AddressId!.Value, ct));
    }

    [HttpPost("{requestId:int}/reject")]
    [EndpointSummary("Reject the quote")]
    [ProducesResponseType(typeof(SheinCustomerRequestView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Reject(int requestId, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        return Respond(await requests.RejectAsync(userId, requestId, ct));
    }

    [HttpPost("{requestId:int}/cancel")]
    [EndpointSummary("Cancel my request")]
    [EndpointDescription("Allowed while Submitted, Quoted or Confirmed and before a deposit is recorded (409 deposit_paid).")]
    [ProducesResponseType(typeof(SheinCustomerRequestView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Cancel(int requestId, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        return Respond(await requests.CancelAsync(userId, requestId, ct));
    }

    private IActionResult Respond<T>(Ecommerce.Application.Common.Outcome<T> result) =>
        result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
}

/// <summary>Admin list and processing of all SHEIN requests.</summary>
[ApiController]
[Route("api/admin/shein/requests")]
[Authorize(Policy = "CurrentAdmin")]
public sealed class AdminSheinRequestsController(SheinRequestsService requests, IStringLocalizer<SharedResource> text)
    : ApplicationControllerBase(text)
{
    [HttpGet]
    [EndpointSummary("List SHEIN requests")]
    [EndpointDescription("Newest first. Optional filters: status, batchId, from/to (created date, to is exclusive). page (from 1), pageSize (1-100, default 20). Includes SHEIN price, deposit, remaining, batch and shippingShare (this request's part of the batch shipping, in the batch currency).")]
    [ProducesResponseType(typeof(SheinAdminRequestView[]), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    public async Task<IActionResult> List([FromQuery] SheinRequestStatus? status, [FromQuery] int? batchId,
        [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (Paging.Invalid(page, pageSize)) return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
        return Ok(await requests.ListAsync(new(status, batchId, from?.UtcDateTime, to?.UtcDateTime),
            (page - 1) * pageSize, pageSize, ct));
    }

    [HttpGet("{requestId:int}")]
    [EndpointSummary("Get a SHEIN request")]
    [ProducesResponseType(typeof(SheinAdminRequestView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    public async Task<IActionResult> Get(int requestId, CancellationToken ct) => Respond(await requests.GetAsync(requestId, ct));

    [HttpPut("{requestId:int}/quote")]
    [EndpointSummary("Send or change the quote")]
    [EndpointDescription("Allowed while Submitted or Quoted. total = unitPrice x quantity + localShippingFee. The unit price must be greater than sheinUnitPrice x the country's current rate, otherwise 400 price_below_cost. Deposit rules follow the configured mode (deposit_required / invalid_deposit / deposit_is_calculated).")]
    [ProducesResponseType(typeof(SheinAdminRequestView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Quote(int requestId, SheinQuoteRequest x, CancellationToken ct) =>
        Respond(await requests.QuoteAsync(requestId, new(x.SheinUnitPrice!.Value, x.UnitPrice!.Value, x.LocalShippingFee,
            x.Deposit, x.QuoteExpiresAt!.Value.UtcDateTime), ct));

    [HttpPut("{requestId:int}/deposit")]
    [EndpointSummary("Record the deposit payment")]
    [EndpointDescription("Allowed while Confirmed. The request can join a batch only when the paid deposit is at least the required deposit.")]
    [ProducesResponseType(typeof(SheinAdminRequestView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Deposit(int requestId, SheinDepositPaymentRequest x, CancellationToken ct) =>
        Respond(await requests.RecordDepositAsync(requestId, new(x.Amount!.Value, x.PaidAt?.UtcDateTime, x.PaymentMethod, x.Note), ct));

    [HttpPost("{requestId:int}/deliver")]
    [EndpointSummary("Mark as delivered to the Customer")]
    [EndpointDescription("Allowed while Arrived.")]
    [ProducesResponseType(typeof(SheinAdminRequestView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Deliver(int requestId, CancellationToken ct) => Respond(await requests.DeliverAsync(requestId, ct));

    [HttpPost("{requestId:int}/fail")]
    [EndpointSummary("Mark as failed")]
    [EndpointDescription("Allowed while OrderedFromShein or Arrived. If a deposit was paid, refundStatus becomes Pending until the refund is recorded.")]
    [ProducesResponseType(typeof(SheinAdminRequestView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Fail(int requestId, SheinFailRequest x, CancellationToken ct) =>
        Respond(await requests.FailAsync(requestId, new(x.Reason!.Value, x.Note), ct));

    [HttpPost("{requestId:int}/refund")]
    [EndpointSummary("Record the deposit refund")]
    [EndpointDescription("Allowed when refundStatus is Pending (409 refund_not_pending otherwise).")]
    [ProducesResponseType(typeof(SheinAdminRequestView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Refund(int requestId, SheinRefundRequest x, CancellationToken ct) =>
        Respond(await requests.RecordRefundAsync(requestId, new(x.RefundedAt?.UtcDateTime, x.Note), ct));

    private IActionResult Respond<T>(Ecommerce.Application.Common.Outcome<T> result) =>
        result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
}

/// <summary>Admin SHEIN purchase batches.</summary>
[ApiController]
[Route("api/admin/shein/batches")]
[Authorize(Policy = "CurrentAdmin")]
public sealed class AdminSheinBatchesController(SheinBatchesService batches, IStringLocalizer<SharedResource> text)
    : ApplicationControllerBase(text)
{
    [HttpGet]
    [EndpointSummary("List SHEIN batches")]
    [EndpointDescription("Newest order date first, each with its money summary (financials). page/pageSize as usual.")]
    [ProducesResponseType(typeof(SheinBatchView[]), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (Paging.Invalid(page, pageSize)) return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
        return Ok(await batches.ListAsync((page - 1) * pageSize, pageSize, ct));
    }

    [HttpGet("{batchId:int}")]
    [EndpointSummary("Get a batch with its requests")]
    [ProducesResponseType(typeof(SheinBatchDetailsView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    public async Task<IActionResult> Get(int batchId, CancellationToken ct) => Respond(await batches.GetAsync(batchId, ct));

    [HttpPost]
    [EndpointSummary("Create a batch (order from SHEIN)")]
    [EndpointDescription("Select the requests ordered now and enter the batch costs once. All requests move to OrderedFromShein. Errors: 400 invalid_batch, 400 batch_mixed_countries, 404 shein_request_not_found, 409 batch_request_not_eligible (not Confirmed, deposit not paid, or already in a batch).")]
    [ProducesResponseType(typeof(SheinBatchDetailsView), 201)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Create(CreateSheinBatchRequest x, CancellationToken ct)
    {
        var result = await batches.CreateAsync(new(x.RequestIds, x.OrderedAt?.UtcDateTime, x.SheinOrderNumber, x.Notes,
            x.ExchangeRate, x.TotalPaidToShein, x.TotalShipping), ct);
        return result.Error is { } error
            ? FailureResponse(error)
            : CreatedAtAction(nameof(Get), new { batchId = result.Value!.Batch.Id }, result.Value);
    }

    [HttpPut("{batchId:int}/costs")]
    [EndpointSummary("Update the batch rate and costs")]
    [EndpointDescription("Replaces exchangeRate, totalPaidToShein, totalShipping, sheinOrderNumber and notes (e.g. when the shipping invoice arrives).")]
    [ProducesResponseType(typeof(SheinBatchDetailsView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    public async Task<IActionResult> UpdateCosts(int batchId, SheinBatchCostsRequest x, CancellationToken ct) =>
        Respond(await batches.UpdateCostsAsync(batchId, new(x.ExchangeRate!.Value, x.TotalPaidToShein, x.TotalShipping,
            x.SheinOrderNumber, x.Notes), ct));

    [HttpPost("{batchId:int}/arrived")]
    [EndpointSummary("Mark the batch as arrived")]
    [EndpointDescription("Its OrderedFromShein requests become Arrived. 409 batch_already_arrived if already recorded.")]
    [ProducesResponseType(typeof(SheinBatchDetailsView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Arrived(int batchId, SheinBatchArrivedRequest x, CancellationToken ct) =>
        Respond(await batches.MarkArrivedAsync(batchId, x.ArrivedAt?.UtcDateTime, ct));

    private IActionResult Respond<T>(Ecommerce.Application.Common.Outcome<T> result) =>
        result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
}

internal static class Paging
{
    public static bool Invalid(int page, int pageSize) =>
        page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue;
}
