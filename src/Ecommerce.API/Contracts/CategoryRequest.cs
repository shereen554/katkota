using System.ComponentModel.DataAnnotations;

namespace Ecommerce.API.Contracts;

public class CategoryRequest
{
    [Required(ErrorMessage = "CategoryNameRequired")]
    [StringLength(200, ErrorMessage = "CategoryNameLength")]
    [System.ComponentModel.Description("Category name; required, maximum 200 characters.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "CategorySlugRequired")]
    [StringLength(220, ErrorMessage = "CategorySlugLength")]
    [RegularExpression(@"^[\p{L}\p{N}]+(?:-[\p{L}\p{N}]+)*$", ErrorMessage = "CategorySlugInvalid")]
    [System.ComponentModel.Description("Unique slug, maximum 220 characters; letters and digits separated by hyphens, stored lowercase.")]
    public string Slug { get; set; } = "";

    [System.ComponentModel.Description("Optional description; stored as submitted, not automatically translated.")]
    [StringLength(4000, ErrorMessage = "DescriptionLength")]
    public string? Description { get; set; }

    [StringLength(1000, ErrorMessage = "CategoryImageLength")]
    [Url(ErrorMessage = "CategoryImageInvalid")]
    [System.ComponentModel.Description("Optional valid image URL, maximum 1000 characters; no file upload.")]
    public string? ImageUrl { get; set; }

    [System.ComponentModel.Description("Parent Category integer ID, or null for a root. Cannot reference itself or a descendant.")]
    public int? ParentCategoryId { get; set; }
    [System.ComponentModel.Description("Whether the Category is active; defaults to true. Deactivation is not deletion.")]
    public bool IsActive { get; set; } = true;
}

public record CategoryResponse(int Id, string Name, string Slug, string? Description,
    string? ImageUrl, int? ParentCategoryId, bool IsActive, DateTime CreatedAt, DateTime? UpdatedAt);
