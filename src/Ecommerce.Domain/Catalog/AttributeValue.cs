using Ecommerce.Domain.Common;

namespace Ecommerce.Domain.Catalog;

public class AttributeValue : BaseEntity
{
    public Guid AttributeDefinitionId { get; set; }

    public string Value { get; set; } = null!;
    public int SortOrder { get; set; }

    public AttributeDefinition AttributeDefinition { get; set; } = null!;

    public ICollection<VariantAttributeValue> Variants { get; set; } = new List<VariantAttributeValue>();
}
