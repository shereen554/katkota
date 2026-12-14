using Ecommerce.Domain.Common;
using Ecommerce.Domain.Orders;

namespace Ecommerce.Domain.Catalog;

public class ProductVariant : BaseEntity
{
    public int ProductId { get; set; }

    public string Sku { get; set; } = null!;
    public string? Barcode { get; set; }

    // Price and stock are per Company: see CompanyVariantOffer.

    public bool IsActive { get; set; } = true;

    public Product Product { get; set; } = null!;

    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
    public ICollection<VariantAttributeValue> AttributeValues { get; set; } = new List<VariantAttributeValue>();

    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public ICollection<CompanyVariantOffer> CompanyOffers { get; set; } = new List<CompanyVariantOffer>();
}
