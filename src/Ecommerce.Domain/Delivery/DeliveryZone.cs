using Ecommerce.Domain.Common;

namespace Ecommerce.Domain.Delivery;

/// <summary>A governorate we deliver to, with its delivery fee for regular Orders. Managed by the Admin.</summary>
public class DeliveryZone : IntEntity
{
    public string Name { get; set; } = null!;
    public decimal Fee { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Delivery options for regular Orders (one row, Id = 1). When <see cref="FreeDeliveryThreshold"/> is set, an
/// Order whose items total reaches it gets free delivery; null turns free delivery off.
/// </summary>
public class DeliverySettings
{
    public const int SingletonId = 1;
    public int Id { get; set; } = SingletonId;
    public decimal? FreeDeliveryThreshold { get; set; }
    public DateTime? UpdatedAt { get; set; }

    /// <summary>The fee for an Order with this items total delivered to this zone.</summary>
    public decimal FeeFor(DeliveryZone zone, decimal itemsTotal) =>
        FreeDeliveryThreshold is { } threshold && itemsTotal >= threshold ? 0 : zone.Fee;
}
