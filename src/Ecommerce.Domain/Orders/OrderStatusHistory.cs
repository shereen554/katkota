using Ecommerce.Domain.Common;
using Ecommerce.Domain.Enums;

namespace Ecommerce.Domain.Orders;

/// <summary>
/// One status change: either the whole Order (OrderStatus) or one Company's Shipment (ShipmentId + ShipmentStatus).
/// CreatedAt is when it changed; ChangedByUserId is who changed it (null for system changes).
/// </summary>
public class OrderStatusHistory : BaseEntity
{
    public Guid OrderId { get; set; }
    public Guid? ShipmentId { get; set; }

    public OrderStatus? OrderStatus { get; set; }
    public ShipmentStatus? ShipmentStatus { get; set; }

    /// <summary>Set when this row records a delay reported for the part.</summary>
    public DelayReason? DelayReason { get; set; }

    public Guid? ChangedByUserId { get; set; }
    public string? Note { get; set; }

    public Order Order { get; set; } = null!;
    public Shipment? Shipment { get; set; }
}
