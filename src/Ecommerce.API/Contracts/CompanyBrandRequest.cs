using System.ComponentModel.DataAnnotations;

namespace Ecommerce.API.Contracts;

public sealed class CompanyBrandRequest
{
    [Required(ErrorMessage = "BrandNameRequired")]
    [StringLength(200, ErrorMessage = "BrandNameLength")]
    public string Name { get; set; } = "";
    [StringLength(1000, ErrorMessage = "BrandLogoLength")]
    [Url(ErrorMessage = "BrandLogoInvalid")]
    public string? LogoUrl { get; set; }
    [StringLength(4000, ErrorMessage = "DescriptionLength")]
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
