using Ecommerce.Domain.Common;

namespace Ecommerce.Domain.Orders;

public class OrderAddress : BaseEntity
{
    public Guid OrderId { get; set; }

    public string FullName { get; set; } = null!;
    public string Phone { get; set; } = null!;

    public string Country { get; set; } = null!;
    public string City { get; set; } = null!;
    /// <summary>Governorate (delivery zone) name at checkout.</summary>
    public string? Governorate { get; set; }
    public string? Area { get; set; }
    public string Street { get; set; } = null!;

    public string? Building { get; set; }
    public string? Floor { get; set; }
    public string? Apartment { get; set; }

    public Order Order { get; set; } = null!;
}
