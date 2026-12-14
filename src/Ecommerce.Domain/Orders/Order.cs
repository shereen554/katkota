using Ecommerce.Domain.Common;
using Ecommerce.Domain.Enums;

namespace Ecommerce.Domain.Orders;

public class Order : BaseEntity
{
    public Guid UserId { get; set; }

    public string OrderNumber { get; set; } = null!;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public decimal Subtotal { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal Total { get; set; }

    public string? Notes { get; set; }

    public DateTime? ConfirmedAt { get; set; }
    /// <summary>One package from our warehouse to the Customer.</summary>
    public string? CarrierName { get; set; }
    public string? TrackingNumber { get; set; }
    public DateTime? ShippedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? CancelledAt { get; set; }

    public OrderAddress ShippingAddress { get; set; } = null!;
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

    public Payment? Payment { get; set; }

    /// <summary>One part per Company that has items in this Order, sent to our warehouse.</summary>
    public ICollection<Shipment> Shipments { get; set; } = new List<Shipment>();

    /// <summary>Every Order or Shipment status change, oldest first.</summary>
    public ICollection<OrderStatusHistory> StatusHistory { get; set; } = new List<OrderStatusHistory>();
}
