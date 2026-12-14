using Ecommerce.Domain.Common;

namespace Ecommerce.Domain.Customers;

public class Address : BaseEntity
{
    public Guid UserId { get; set; }

    public string? Title { get; set; }

    public string FullName { get; set; } = null!;
    public string Phone { get; set; } = null!;

    public string Country { get; set; } = null!;
    public string City { get; set; } = null!;
    public string? Area { get; set; }
    public string Street { get; set; } = null!;

    public string? Building { get; set; }
    public string? Floor { get; set; }
    public string? Apartment { get; set; }

    public bool IsDefault { get; set; }

    /// <summary>Governorate used for the delivery fee. Required to check out (older addresses may lack it).</summary>
    public int? DeliveryZoneId { get; set; }
    public Ecommerce.Domain.Delivery.DeliveryZone? DeliveryZone { get; set; }
}
