using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Ecommerce.API.Contracts;

public class CompanyRequest
{
    [System.ComponentModel.Description("Company name; required, unique among non-deleted Companies, maximum 200 characters.")]
    [Required(ErrorMessage = "CompanyNameRequired")]
    [StringLength(200, ErrorMessage = "CompanyNameLength")]
    public string Name { get; set; } = "";

    [System.ComponentModel.Description("Optional valid logo URL, maximum 1000 characters; no file upload.")]
    [StringLength(1000, ErrorMessage = "CompanyLogoLength")]
    [Url(ErrorMessage = "CompanyLogoInvalid")]
    public string? LogoUrl { get; set; }

    [System.ComponentModel.Description("Optional description; stored as submitted, not automatically translated.")]
    [StringLength(4000, ErrorMessage = "DescriptionLength")]
    public string? Description { get; set; }

    [System.ComponentModel.Description("Optional valid Company website URL, maximum 500 characters.")]
    [StringLength(500, ErrorMessage = "CompanyWebsiteLength")]
    [Url(ErrorMessage = "CompanyWebsiteInvalid")]
    public string? Website { get; set; }

    [System.ComponentModel.Description("Whether the Company is active; defaults to true. Deactivation is not deletion.")]
    public bool IsActive { get; set; } = true;

    [System.ComponentModel.Description("Days this Company needs to deliver its part of a confirmed Order to our warehouse (0-60, default 2). After that the part is shown as late.")]
    [Range(0, 60, ErrorMessage = "CompanyPreparationDaysInvalid")]
    public int PreparationDays { get; set; } = 2;
}

public record CompanyResponse(int Id, string Name, string? LogoUrl, string? Description,
    string? Website, bool IsActive, int PreparationDays, DateTime CreatedAt, DateTime? UpdatedAt);
