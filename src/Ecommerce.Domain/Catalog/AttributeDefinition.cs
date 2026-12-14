using Ecommerce.Domain.Common;

namespace Ecommerce.Domain.Catalog;

public class AttributeDefinition : BaseEntity
{
    public string Name { get; set; } = null!;
    public string? DisplayName { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<AttributeValue> Values { get; set; } = new List<AttributeValue>();
}
