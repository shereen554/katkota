using Ecommerce.API.Contracts;
using Ecommerce.Application.Common;
using Ecommerce.Application.Identity;
using Ecommerce.Application.Orders;
using Ecommerce.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace Ecommerce.API.Controllers;

/// <summary>The signed-in Customer's Orders.</summary>
[ApiController]
[Route("api/orders")]
[Authorize(Policy = "CurrentCustomer")]
public sealed class OrdersController(OrdersService orders, AccountService accounts, IStringLocalizer<SharedResource> text)
    : ApplicationControllerBase(text)
{
    [HttpPost("checkout")]
    [EndpointSummary("Checkout: turn my cart into one Order (Cash on Delivery)")]
    [EndpointDescription("Creates ONE Order for the whole cart, even when items come from several Companies. Stock is checked and reserved, prices (including active discounts) and the address are copied, and the cart is emptied. shippingCost = the address governorate's delivery fee, or 0 when the items total reaches the free-delivery threshold; it is fixed at checkout. Status starts as Pending until the Admin confirms. Errors: 404 address_not_found, 400 address_zone_required (the address has no active governorate), 409 cart_empty, 409 offer_unavailable, 409 insufficient_stock.")]
    [ProducesResponseType(typeof(CustomerOrderView), 201)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Checkout(CheckoutRequest x, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        var result = await orders.CheckoutAsync(userId, new(x.AddressId!.Value, x.Notes), ct);
        return result.Error is { } error
            ? FailureResponse(error)
            : CreatedAtAction(nameof(Get), new { orderId = result.Value!.Id }, result.Value);
    }

    [HttpGet("checkout-preview")]
    [EndpointSummary("Checkout totals for my cart and an address")]
    [EndpointDescription("Shows itemsTotal, deliveryFee (by the address's governorate), total, the free-delivery threshold and amountToFreeDelivery. canCheckout is false when the cart is empty, an item is unavailable or short of stock, or the address has no active governorate (deliveryFee null). Changes nothing.")]
    [ProducesResponseType(typeof(CheckoutPreviewView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    public async Task<IActionResult> Preview([FromQuery] Guid addressId, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        return Respond(await orders.PreviewAsync(userId, addressId, ct));
    }

    [HttpGet]
    [EndpointSummary("My Orders")]
    [EndpointDescription("Newest first; optional status; page/pageSize (1-100). needsDecision = an item has a problem and waits for my choice.")]
    [ProducesResponseType(typeof(CustomerOrderView[]), 200)]
    public async Task<IActionResult> List([FromQuery] OrderStatus? status, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        if (Paging.Invalid(page, pageSize)) return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
        return Ok(await orders.ListMineAsync(userId, status, (page - 1) * pageSize, pageSize, ct));
    }

    [HttpGet("{orderId:guid}")]
    [EndpointSummary("One of my Orders")]
    [ProducesResponseType(typeof(CustomerOrderView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    public async Task<IActionResult> Get(Guid orderId, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        return Respond(await orders.GetMineAsync(userId, orderId, ct));
    }

    [HttpPost("{orderId:guid}/cancel")]
    [EndpointSummary("Cancel my Order")]
    [EndpointDescription("Only while Pending (before the Admin confirms). Reserved stock is returned. 409 invalid_order_status otherwise.")]
    [ProducesResponseType(typeof(CustomerOrderView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Cancel(Guid orderId, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        return Respond(await orders.CancelAsync(userId, orderId, ct));
    }

    [HttpPost("{orderId:guid}/items/{itemId:guid}/decision")]
    [EndpointSummary("Choose what to do with an item that has a problem")]
    [EndpointDescription("For an item with status ProblemReported: Wait keeps it (CustomerWaiting) and the Order waits; Remove drops it and reduces the total. A waiting item can still be removed later. Without an answer the Order waits.")]
    [ProducesResponseType(typeof(CustomerOrderView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Decide(Guid orderId, Guid itemId, ItemDecisionRequest x, CancellationToken ct)
    {
        if (await accounts.CurrentCustomerIdAsync(User) is not { } userId) return Forbid();
        return Respond(await orders.DecideAsync(userId, orderId, itemId, x.Decision!.Value, ct));
    }

    private IActionResult Respond<T>(Outcome<T> result) => result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
}

/// <summary>Admin Orders, warehouse receiving and the late list.</summary>
[ApiController]
[Authorize(Policy = "CurrentAdmin")]
public sealed class AdminOrdersController(AdminOrdersService orders, CompanyOrderPartsService parts, AccountService accounts,
    IStringLocalizer<SharedResource> text) : ApplicationControllerBase(text)
{
    [HttpGet("api/admin/orders")]
    [EndpointSummary("List Orders")]
    [EndpointDescription("Filters: status, late=true (a Company part passed its due date), from/to (created, to exclusive), search (order number). partsReceived/partsTotal show warehouse progress, e.g. 2 of 3.")]
    [ProducesResponseType(typeof(AdminOrderSummaryView[]), 200)]
    public async Task<IActionResult> List([FromQuery] OrderStatus? status, [FromQuery] bool late = false,
        [FromQuery] DateTimeOffset? from = null, [FromQuery] DateTimeOffset? to = null, [FromQuery] string? search = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (Paging.Invalid(page, pageSize)) return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
        return Ok(await orders.ListAsync(new(status, late, from?.UtcDateTime, to?.UtcDateTime, search?.Trim()),
            (page - 1) * pageSize, pageSize, ct));
    }

    [HttpGet("api/admin/orders/{orderId:guid}")]
    [EndpointSummary("Get an Order with its Company parts and history")]
    [ProducesResponseType(typeof(AdminOrderView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    public async Task<IActionResult> Get(Guid orderId, CancellationToken ct) => Respond(await orders.GetAsync(orderId, ct));

    [HttpPost("api/admin/orders/{orderId:guid}/confirm")]
    [EndpointSummary("Confirm a Pending Order")]
    [EndpointDescription("Companies then see their parts; each part is due after that Company's preparationDays.")]
    [ProducesResponseType(typeof(AdminOrderView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Confirm(Guid orderId, CancellationToken ct) =>
        Respond(await orders.ConfirmAsync(orderId, await accounts.CurrentUserIdAsync(User), ct));

    [HttpPost("api/admin/orders/{orderId:guid}/cancel")]
    [EndpointSummary("Cancel an Order (before shipping)")]
    [EndpointDescription("Returns reserved stock of the remaining items and notifies the Customer.")]
    [ProducesResponseType(typeof(AdminOrderView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Cancel(Guid orderId, CancelOrderRequest x, CancellationToken ct) =>
        Respond(await orders.CancelAsync(orderId, x.Note, await accounts.CurrentUserIdAsync(User), ct));

    [HttpPost("api/admin/orders/{orderId:guid}/ship")]
    [EndpointSummary("Ship the consolidated package to the Customer")]
    [EndpointDescription("Allowed when every remaining Company part is ReceivedAtWarehouse (409 parts_not_received). Notifies the Customer.")]
    [ProducesResponseType(typeof(AdminOrderView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Ship(Guid orderId, ShipOrderRequest x, CancellationToken ct) =>
        Respond(await orders.ShipAsync(orderId, new(x.CarrierName, x.TrackingNumber), await accounts.CurrentUserIdAsync(User), ct));

    [HttpPost("api/admin/orders/{orderId:guid}/deliver")]
    [EndpointSummary("Mark delivered (cash collected)")]
    [EndpointDescription("Shipped → Delivered; the Cash on Delivery payment becomes Paid.")]
    [ProducesResponseType(typeof(AdminOrderView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Deliver(Guid orderId, CancellationToken ct) =>
        Respond(await orders.DeliverAsync(orderId, await accounts.CurrentUserIdAsync(User), ct));

    [HttpGet("api/admin/order-parts")]
    [EndpointSummary("Company parts / late list")]
    [EndpointDescription("late=true lists open parts past their due date, most overdue first, with lateByHours and the delay reason. Optional companyId and status.")]
    [ProducesResponseType(typeof(OrderPartListView[]), 200)]
    public async Task<IActionResult> ListParts([FromQuery] int? companyId, [FromQuery] ShipmentStatus? status,
        [FromQuery] bool late = false, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (Paging.Invalid(page, pageSize)) return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
        return Ok(await orders.ListPartsAsync(new(companyId, status, late), (page - 1) * pageSize, pageSize, ct));
    }

    [HttpPost("api/admin/order-parts/{partId:guid}/receive")]
    [EndpointSummary("Receive a Company part at the warehouse")]
    [EndpointDescription("Scan/enter the reference on the package (e.g. ORD-000123-B). 409 part_has_open_problems while an item waits for the Customer or the Company.")]
    [ProducesResponseType(typeof(OrderPartListView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Receive(Guid partId, CancellationToken ct) =>
        Respond(await orders.ReceivePartAsync(partId, await accounts.CurrentUserIdAsync(User), ct));

    [HttpPut("api/admin/order-parts/{partId:guid}/delay")]
    [EndpointSummary("Record why a part is late")]
    [ProducesResponseType(typeof(OrderPartListView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Delay(Guid partId, DelayRequest x, CancellationToken ct) =>
        Respond(await parts.ReportDelayAsync(null, partId, new(x.Reason!.Value, x.Note), await accounts.CurrentUserIdAsync(User), ct));

    [HttpPost("api/admin/order-parts/{partId:guid}/items/{itemId:guid}/problem")]
    [EndpointSummary("Report a problem with an item")]
    [ProducesResponseType(typeof(OrderPartListView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Problem(Guid partId, Guid itemId, ItemProblemRequest x, CancellationToken ct) =>
        Respond(await parts.ReportProblemAsync(null, partId, itemId, new(x.Problem!.Value, x.Note), await accounts.CurrentUserIdAsync(User), ct));

    [HttpPost("api/admin/order-parts/{partId:guid}/items/{itemId:guid}/resolve")]
    [EndpointSummary("Mark an item's problem as resolved")]
    [ProducesResponseType(typeof(OrderPartListView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Resolve(Guid partId, Guid itemId, CancellationToken ct) =>
        Respond(await parts.ResolveProblemAsync(null, partId, itemId, await accounts.CurrentUserIdAsync(User), ct));

    private IActionResult Respond<T>(Outcome<T> result) => result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
}

/// <summary>A Company's parts of confirmed Orders: its own items only, no Customer data.</summary>
[ApiController]
[Route("api/companies/{companyId:int}/order-parts")]
[Authorize(Policy = "CurrentCompany")]
public sealed class CompanyOrderPartsController(CompanyOrderPartsService parts, AccountService accounts,
    IStringLocalizer<SharedResource> text) : ApplicationControllerBase(text)
{
    [HttpGet]
    [EndpointSummary("My Company's Order parts")]
    [EndpointDescription("Parts of confirmed Orders. late=true lists my late parts (most overdue first). Write the reference (e.g. ORD-000123-A) on the package sent to the warehouse.")]
    [ProducesResponseType(typeof(OrderPartListView[]), 200)]
    public async Task<IActionResult> List(int companyId, [FromQuery] ShipmentStatus? status, [FromQuery] bool late = false,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (Paging.Invalid(page, pageSize)) return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
        return Ok(await parts.ListAsync(companyId, status, late, (page - 1) * pageSize, pageSize, ct));
    }

    [HttpGet("{partId:guid}")]
    [EndpointSummary("One Order part")]
    [ProducesResponseType(typeof(OrderPartListView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    public async Task<IActionResult> Get(int companyId, Guid partId, CancellationToken ct) =>
        Respond(await parts.GetAsync(companyId, partId, ct));

    [HttpPut("{partId:guid}/status")]
    [EndpointSummary("Update my part: Preparing or SentToWarehouse")]
    [EndpointDescription("SentToWarehouse may include the carrier and tracking number to our warehouse. 409 part_has_open_problems while an item has an unresolved problem.")]
    [ProducesResponseType(typeof(OrderPartListView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Status(int companyId, Guid partId, PartStatusRequest x, CancellationToken ct) =>
        Respond(await parts.UpdateStatusAsync(companyId, partId, new(x.Status!.Value, x.CarrierName, x.TrackingNumber, x.Note),
            await accounts.CurrentUserIdAsync(User), ct));

    [HttpPut("{partId:guid}/delay")]
    [EndpointSummary("Explain why my part is late")]
    [ProducesResponseType(typeof(OrderPartListView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Delay(int companyId, Guid partId, DelayRequest x, CancellationToken ct) =>
        Respond(await parts.ReportDelayAsync(companyId, partId, new(x.Reason!.Value, x.Note), await accounts.CurrentUserIdAsync(User), ct));

    [HttpPost("{partId:guid}/items/{itemId:guid}/problem")]
    [EndpointSummary("Report a problem with one of my items (e.g. out of stock)")]
    [EndpointDescription("The Customer is notified (in-app and WhatsApp) and chooses to wait or remove the item.")]
    [ProducesResponseType(typeof(OrderPartListView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 400)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Problem(int companyId, Guid partId, Guid itemId, ItemProblemRequest x, CancellationToken ct) =>
        Respond(await parts.ReportProblemAsync(companyId, partId, itemId, new(x.Problem!.Value, x.Note), await accounts.CurrentUserIdAsync(User), ct));

    [HttpPost("{partId:guid}/items/{itemId:guid}/resolve")]
    [EndpointSummary("The item is available again")]
    [ProducesResponseType(typeof(OrderPartListView), 200)]
    [ProducesResponseType(typeof(ApiErrorResponse), 409)]
    public async Task<IActionResult> Resolve(int companyId, Guid partId, Guid itemId, CancellationToken ct) =>
        Respond(await parts.ResolveProblemAsync(companyId, partId, itemId, await accounts.CurrentUserIdAsync(User), ct));

    private IActionResult Respond<T>(Outcome<T> result) => result.Error is { } error ? FailureResponse(error) : Ok(result.Value);
}

/// <summary>The signed-in user's in-app notifications (Customer, Company or Admin).</summary>
[ApiController]
[Route("api/notifications")]
[Authorize]
public sealed class NotificationsController(NotificationsService notifications, AccountService accounts,
    IStringLocalizer<SharedResource> text) : ApplicationControllerBase(text)
{
    private readonly IStringLocalizer<SharedResource> localizer = text;

    [HttpGet]
    [EndpointSummary("My notifications")]
    [EndpointDescription("Newest first; unreadOnly; page/pageSize. message is in the request language. Poll periodically (no real-time push).")]
    [ProducesResponseType(typeof(NotificationResponse[]), 200)]
    public async Task<IActionResult> List([FromQuery] bool unreadOnly = false, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (await accounts.CurrentUserIdAsync(User) is not { } userId) return Forbid();
        if (Paging.Invalid(page, pageSize)) return Errors.ApiErrors.Result(HttpContext, 400, "invalid_pagination", "InvalidPagination");
        var items = await notifications.ListAsync(userId, unreadOnly, (page - 1) * pageSize, pageSize, ct);
        return Ok(items.Select(n => new NotificationResponse(n.Id, n.Type, Message(n), n.OrderId, n.OrderItemId,
            n.Reference, n.ProductName, n.CreatedAt, n.ReadAt)).ToArray());
    }

    [HttpGet("unread-count")]
    [EndpointSummary("Number of unread notifications")]
    [ProducesResponseType(typeof(int), 200)]
    public async Task<IActionResult> UnreadCount(CancellationToken ct) =>
        await accounts.CurrentUserIdAsync(User) is { } userId ? Ok(await notifications.UnreadCountAsync(userId, ct)) : Forbid();

    [HttpPost("{notificationId:guid}/read")]
    [EndpointSummary("Mark one notification as read")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiErrorResponse), 404)]
    public async Task<IActionResult> Read(Guid notificationId, CancellationToken ct)
    {
        if (await accounts.CurrentUserIdAsync(User) is not { } userId) return Forbid();
        var result = await notifications.MarkReadAsync(userId, notificationId, ct);
        return result.Error is { } error ? FailureResponse(error) : NoContent();
    }

    [HttpPost("read-all")]
    [EndpointSummary("Mark all my notifications as read")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> ReadAll(CancellationToken ct)
    {
        if (await accounts.CurrentUserIdAsync(User) is not { } userId) return Forbid();
        await notifications.MarkAllReadAsync(userId, ct);
        return NoContent();
    }

    private string Message(NotificationView n) => n.Type switch
    {
        NotificationType.ItemProblem => localizer["NotificationItemProblem", n.ProductName ?? "", n.Reference ?? ""],
        NotificationType.OrderPartLate => localizer["NotificationPartLate", n.Reference ?? ""],
        NotificationType.OrderShipped => localizer["NotificationOrderShipped", n.Reference ?? ""],
        NotificationType.OrderCancelled => localizer["NotificationOrderCancelled", n.Reference ?? ""],
        NotificationType.NewMessage => localizer["NotificationNewMessage", n.Reference ?? ""],
        _ => n.Type.ToString()
    };
}
