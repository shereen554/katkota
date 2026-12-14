using Ecommerce.Domain.Catalog;
using Ecommerce.Domain.Common;
using Ecommerce.Domain.Enums;

namespace Ecommerce.Domain.Orders;

/// <summary>
/// One Company's part of an Order (its items), sent from the Company to our warehouse. <see cref="Reference"/>
/// (e.g. ORD-000123-A) is written on the package so the warehouse knows its Order and Company. The Customer
/// never sees parts; the Company never sees Customer data.
/// </summary>
public class Shipment : BaseEntity
{
    public Guid OrderId { get; set; }
    public int CompanyId { get; set; }
    public string Reference { get; set; } = null!;

    public ShipmentStatus Status { get; set; } = ShipmentStatus.Pending;

    /// <summary>Carrier and tracking number from the Company to the warehouse (optional).</summary>
    public string? CarrierName { get; set; }
    public string? TrackingNumber { get; set; }

    /// <summary>Set when the Order is confirmed: confirmation time + the Company's preparation days.</summary>
    public DateTime? DueAt { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? ReceivedAt { get; set; }

    /// <summary>Latest reported delay reason (the full list is in the Order history).</summary>
    public DelayReason? DelayReason { get; set; }
    public string? DelayNote { get; set; }
    public DateTime? DelayReportedAt { get; set; }
    /// <summary>When the Company and Admins were notified that this part is late (once).</summary>
    public DateTime? LateNotifiedAt { get; set; }

    public Order Order { get; set; } = null!;
    public Company Company { get; set; } = null!;

    public bool IsOpen => Status is ShipmentStatus.Pending or ShipmentStatus.Preparing or ShipmentStatus.SentToWarehouse;
    public bool IsLate(DateTime utcNow) => IsOpen && DueAt is { } due && utcNow > due;
}
