using Ecommerce.Domain.Common;

namespace Ecommerce.Domain.Catalog;

public class Product : IntEntity
{
    public int? BrandId { get; set; }
    public int CategoryId { get; set; }

    public string Name { get; set; } = null!;
    public string SearchName { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string? ShortDescription { get; set; }
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
    public bool IsFeatured { get; set; }

    /// <summary>Customers see a product only after the Admin publishes it (Notion section 3).</summary>
    public bool IsPublished { get; set; }
    public DateTime? PublishedAt { get; set; }

    public Brand? Brand { get; set; }
    public Category Category { get; set; } = null!;

    public ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();
    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
}
