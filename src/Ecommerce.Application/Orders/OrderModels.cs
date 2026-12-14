using Ecommerce.Domain.Enums;

namespace Ecommerce.Application.Orders;

public sealed record CheckoutInput(Guid AddressId, string? Notes);

/// <summary>
/// Totals before placing the Order. canCheckout is false when the cart is empty, an item is unavailable or short
/// of stock, or the address has no active governorate (deliveryFee is then null).
/// </summary>
public sealed record CheckoutPreviewView(decimal ItemsTotal, decimal? DeliveryFee, decimal? Total, string? Governorate,
    decimal? FreeDeliveryThreshold, bool IsFreeDelivery, decimal? AmountToFreeDelivery, bool CanCheckout);

public sealed record OrderFilter(OrderStatus? Status, bool Late, DateTime? From, DateTime? To, string? Search);
public sealed record OrderPartFilter(int? CompanyId, ShipmentStatus? Status, bool Late, bool ConfirmedOrdersOnly = false);

public sealed record OrderAddressView(string FullName, string Phone, string Country, string? Governorate, string City,
    string? Area, string Street, string? Building, string? Floor, string? Apartment);

public sealed record OrderItemView(Guid Id, Guid ProductVariantId, string ProductName, string? VariantDescription,
    string Sku, int CompanyId, string CompanyName, decimal UnitPrice, decimal? OriginalUnitPrice, int? DiscountPercent,
    int Quantity, decimal Total, OrderItemStatus Status, OrderItemProblem? Problem, string? ProblemNote,
    DateTime? ProblemReportedAt);

/// <summary>What the Customer sees: one Order and one package; Company parts are internal.</summary>
public sealed record CustomerOrderView(Guid Id, string OrderNumber, OrderStatus Status, decimal Subtotal,
    decimal ShippingCost, decimal Total, PaymentMethod PaymentMethod, PaymentStatus PaymentStatus, string? Notes,
    OrderAddressView Address, IReadOnlyList<OrderItemView> Items, bool NeedsDecision, string? CarrierName,
    string? TrackingNumber, DateTime CreatedAt, DateTime? ConfirmedAt, DateTime? ShippedAt, DateTime? DeliveredAt,
    DateTime? CancelledAt);

public sealed record OrderPartView(Guid Id, string Reference, int CompanyId, string CompanyName, ShipmentStatus Status,
    string? CarrierName, string? TrackingNumber, DateTime? DueAt, bool IsLate, double? LateByHours, DateTime? SentAt,
    DateTime? ReceivedAt, DelayReason? DelayReason, string? DelayNote, DateTime? DelayReportedAt,
    IReadOnlyList<OrderItemView> Items);

public sealed record OrderHistoryView(DateTime At, OrderStatus? OrderStatus, string? PartReference,
    ShipmentStatus? PartStatus, DelayReason? DelayReason, Guid? ChangedByUserId, string? Note);

public sealed record AdminOrderSummaryView(Guid Id, string OrderNumber, Guid CustomerId, string? CustomerEmail,
    OrderStatus Status, decimal Total, int ItemCount, int PartsReceived, int PartsTotal, bool IsLate,
    bool NeedsCustomerDecision, DateTime CreatedAt);

public sealed record AdminOrderView(Guid Id, string OrderNumber, Guid CustomerId, string? CustomerEmail,
    OrderStatus Status, decimal Subtotal, decimal ShippingCost, decimal Total, PaymentMethod PaymentMethod,
    PaymentStatus PaymentStatus, string? Notes, OrderAddressView Address, IReadOnlyList<OrderItemView> Items,
    IReadOnlyList<OrderPartView> Parts, int PartsReceived, int PartsTotal, bool IsLate, string? CarrierName,
    string? TrackingNumber, DateTime CreatedAt, DateTime? ConfirmedAt, DateTime? ShippedAt, DateTime? DeliveredAt,
    DateTime? CancelledAt, IReadOnlyList<OrderHistoryView> History);

/// <summary>Admin late list / Company list: one part with its Order number and Order status.</summary>
public sealed record OrderPartListView(string OrderNumber, OrderStatus OrderStatus, OrderPartView Part);

public sealed record PartStatusInput(ShipmentStatus Status, string? CarrierName, string? TrackingNumber, string? Note);
public sealed record DelayInput(DelayReason Reason, string? Note);
public sealed record ItemProblemInput(OrderItemProblem Problem, string? Note);
public sealed record ShipOrderInput(string? CarrierName, string? TrackingNumber);

public sealed record NotificationView(Guid Id, NotificationType Type, Guid? OrderId, Guid? OrderItemId,
    string? Reference, string? ProductName, DateTime CreatedAt, DateTime? ReadAt);
