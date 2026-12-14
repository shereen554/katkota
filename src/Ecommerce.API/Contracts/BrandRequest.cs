using System.ComponentModel.DataAnnotations;

namespace Ecommerce.API.Contracts;

public class BrandRequest
{
    [Required(ErrorMessage = "BrandNameRequired")]
    [StringLength(200, ErrorMessage = "BrandNameLength")]
    [System.ComponentModel.Description("Brand name; required, maximum 200 characters; unique globally among non-deleted brands.")]
    public string Name { get; set; } = "";

    [System.ComponentModel.Description("Integer ID of a company to link to this shared Brand.")]
    public int CompanyId { get; set; }

    [StringLength(1000, ErrorMessage = "BrandLogoLength")]
    [Url(ErrorMessage = "BrandLogoInvalid")]
    [System.ComponentModel.Description("Optional valid logo URL, maximum 1000 characters; no file upload.")]
    public string? LogoUrl { get; set; }
    [System.ComponentModel.Description("Optional Brand description; stored as submitted, not automatically translated.")]
    [StringLength(4000, ErrorMessage = "DescriptionLength")]
    public string? Description { get; set; }
    [System.ComponentModel.Description("Whether the Brand is active; defaults to true. Deactivation is not deletion.")]
    public bool IsActive { get; set; } = true;
}

public record BrandResponse(int Id, string Name, string? LogoUrl, string? Description,
    int[] CompanyIds, bool IsActive, DateTime CreatedAt, DateTime? UpdatedAt);
