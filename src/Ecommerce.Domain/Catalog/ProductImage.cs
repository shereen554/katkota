using Ecommerce.Domain.Common;

namespace Ecommerce.Domain.Catalog;

public class ProductImage : BaseEntity
{
    public int ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }

    public string ImageUrl { get; set; } = null!;
    /// <summary>Optional text describing the image, for screen readers and search engines.</summary>
    public string? AltText { get; set; }
    public bool IsMain { get; set; }
    public int SortOrder { get; set; }

    public Product Product { get; set; } = null!;
    public ProductVariant? ProductVariant { get; set; }
}
