using System.ComponentModel.DataAnnotations;

namespace Ecommerce.API.Contracts;

public class ProductRequest
{
    [Required(ErrorMessage = "ProductNameRequired")]
    [StringLength(250, ErrorMessage = "ProductNameLength")]
    [System.ComponentModel.Description("Product name; required, maximum 250 characters.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "ProductSlugRequired")]
    [StringLength(280, ErrorMessage = "ProductSlugLength")]
    [RegularExpression(@"^[\p{L}\p{N}]+(?:-[\p{L}\p{N}]+)*$", ErrorMessage = "ProductSlugInvalid")]
    [System.ComponentModel.Description("Unique Product slug, maximum 280 characters; letters and digits separated by hyphens, stored lowercase.")]
    public string Slug { get; set; } = "";

    [StringLength(1000, ErrorMessage = "ProductShortDescriptionLength")]
    [System.ComponentModel.Description("Optional short description, maximum 1000 characters.")]
    public string? ShortDescription { get; set; }
    [System.ComponentModel.Description("Optional description; stored as submitted, not automatically translated.")]
    [StringLength(4000, ErrorMessage = "DescriptionLength")]
    public string? Description { get; set; }
    [System.ComponentModel.Description("Integer ID of an existing, non-deleted Category; changing it moves the Product.")]
    public int CategoryId { get; set; }
    [System.ComponentModel.Description("Optional integer Brand ID. Omit or send null for a product without a Brand.")]
    public int? BrandId { get; set; }
    [System.ComponentModel.Description("Whether the Product is active; defaults to true. Customers see the Product only after POST /api/products/{productId}/publish; new Products start unpublished.")]
    public bool IsActive { get; set; } = true;
    [System.ComponentModel.Description("Whether the Product is featured; defaults to false.")]
    public bool IsFeatured { get; set; }
}

public record ProductResponse(int Id, string Name, string Slug, string? ShortDescription,
    string? Description, int? BrandId, int CategoryId, bool IsActive, bool IsFeatured,
    DateTime CreatedAt, DateTime? UpdatedAt, bool IsPublished, DateTime? PublishedAt);

/// <summary>Upload form (multipart/form-data) for a new product image.</summary>
public sealed class ProductImageUploadRequest
{
    [System.ComponentModel.Description("The image file: JPEG, PNG or WebP, up to 5 MB. Required.")]
    public IFormFile? File { get; set; }

    [StringLength(300, ErrorMessage = "ImageAltTextLength")]
    [System.ComponentModel.Description("Optional text describing the image, maximum 300 characters.")]
    public string? AltText { get; set; }

    [System.ComponentModel.Description("Optional variant ID of this product; empty for a general product image.")]
    public Guid? ProductVariantId { get; set; }

    [Range(0, 10000, ErrorMessage = "ImageSortOrderInvalid")]
    [System.ComponentModel.Description("Display order, lowest first (0-10000). Defaults to 0.")]
    public int SortOrder { get; set; }

    [System.ComponentModel.Description("Make this the product's main image. The first image is always main.")]
    public bool IsMain { get; set; }
}

/// <summary>Image details (JSON). The file cannot be replaced: delete the image and upload a new one.</summary>
public sealed class ProductImageRequest
{
    [StringLength(300, ErrorMessage = "ImageAltTextLength")]
    [System.ComponentModel.Description("Optional text describing the image, maximum 300 characters.")]
    public string? AltText { get; set; }

    [System.ComponentModel.Description("Optional variant ID of this product; null for a general product image.")]
    public Guid? ProductVariantId { get; set; }

    [Range(0, 10000, ErrorMessage = "ImageSortOrderInvalid")]
    [System.ComponentModel.Description("Display order, lowest first (0-10000). Defaults to 0.")]
    public int SortOrder { get; set; }

    [System.ComponentModel.Description("Make this the product's main image. The first image is always main.")]
    public bool IsMain { get; set; }
}
