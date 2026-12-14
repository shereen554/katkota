using Ecommerce.Domain.Catalog;
using Ecommerce.Domain.Common;

namespace Ecommerce.Domain.Carts;

/// <summary>
/// One selected Company offer for a Product Variant. The same Variant from two
/// Companies is two cart items because each Company has its own price and stock.
/// Price is not stored here; it is read from the live offer at checkout.
/// The Variant is reached through <see cref="Offer"/>; there is no separate Variant link.
/// </summary>
public class CartItem : BaseEntity
{
    public Guid CartId { get; set; }
    public Guid ProductVariantId { get; set; }
    public int CompanyId { get; set; }

    public int Quantity { get; set; }

    public Cart Cart { get; set; } = null!;
    public CompanyVariantOffer Offer { get; set; } = null!;
}
