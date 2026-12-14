namespace Ecommerce.Domain.Catalog;

public class VariantAttributeValue
{
    public Guid ProductVariantId { get; set; }
    public Guid AttributeValueId { get; set; }

    public ProductVariant ProductVariant { get; set; } = null!;
    public AttributeValue AttributeValue { get; set; } = null!;
}
