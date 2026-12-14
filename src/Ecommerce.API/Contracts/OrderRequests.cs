using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Ecommerce.Domain.Enums;

namespace Ecommerce.API.Contracts;

public sealed class CheckoutRequest
{
    [Description("One of my saved addresses (GET /api/addresses). It is copied into the Order.")]
    [Required(ErrorMessage = "AddressNotFound")]
    public Guid? AddressId { get; set; }

    [Description("Optional note for the Order, up to 1000 characters.")]
    [StringLength(1000, ErrorMessage = "OrderNotesLength")]
    public string? Notes { get; set; }
}

public sealed class ItemDecisionRequest
{
    [Description("Wait (keep the item; the Order waits) or Remove (drop it; the total is reduced).")]
    [Required(ErrorMessage = "OrderDecisionInvalid")]
    public CustomerItemDecision? Decision { get; set; }
}

public sealed class CancelOrderRequest
{
    [StringLength(1000, ErrorMessage = "OrderNotesLength")]
    public string? Note { get; set; }
}

public sealed class ShipOrderRequest
{
    [Description("Carrier delivering the package to the Customer (optional).")]
    [StringLength(200, ErrorMessage = "OrderShippingFieldLength")]
    public string? CarrierName { get; set; }

    [StringLength(200, ErrorMessage = "OrderShippingFieldLength")]
    public string? TrackingNumber { get; set; }
}

public sealed class PartStatusRequest
{
    [Description("Preparing or SentToWarehouse. Receiving at the warehouse is done by the Admin.")]
    [Required(ErrorMessage = "OrderPartStatusInvalid")]
    public ShipmentStatus? Status { get; set; }

    [Description("Carrier from the Company to our warehouse (optional, with SentToWarehouse).")]
    [StringLength(200, ErrorMessage = "OrderShippingFieldLength")]
    public string? CarrierName { get; set; }

    [StringLength(200, ErrorMessage = "OrderShippingFieldLength")]
    public string? TrackingNumber { get; set; }

    [StringLength(1000, ErrorMessage = "OrderNotesLength")]
    public string? Note { get; set; }
}

public sealed class DelayRequest
{
    [Description("OutOfStock, SupplierDelay, CarrierDelay, CompanyNotResponding or Other (Other needs a note).")]
    [Required(ErrorMessage = "OrderDelayInvalid")]
    public DelayReason? Reason { get; set; }

    [StringLength(1000, ErrorMessage = "OrderNotesLength")]
    public string? Note { get; set; }
}

public sealed class ItemProblemRequest
{
    [Description("OutOfStock, Damaged or Other (Other needs a note). The Customer is notified and chooses to wait or remove the item.")]
    [Required(ErrorMessage = "OrderItemProblemInvalid")]
    public OrderItemProblem? Problem { get; set; }

    [StringLength(1000, ErrorMessage = "OrderNotesLength")]
    public string? Note { get; set; }
}

/// <summary>A notification with its text in the request language (Accept-Language).</summary>
public sealed record NotificationResponse(Guid Id, NotificationType Type, string Message, Guid? OrderId, Guid? OrderItemId,
    string? Reference, string? ProductName, DateTime CreatedAt, DateTime? ReadAt);
