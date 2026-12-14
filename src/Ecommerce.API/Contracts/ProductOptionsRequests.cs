using System.ComponentModel.DataAnnotations;

namespace Ecommerce.API.Contracts;

public sealed class AttributeRequest
{
    [Required(ErrorMessage = "AttributeNameRequired")]
    [StringLength(100, ErrorMessage = "AttributeNameLength")]
    public string Name { get; set; } = "";
    [StringLength(150, ErrorMessage = "AttributeDisplayNameLength")]
    public string? DisplayName { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class AttributeValueRequest
{
    [Required(ErrorMessage = "ValueRequired")]
    [StringLength(150, ErrorMessage = "ValueLength")]
    public string Value { get; set; } = "";
    [Range(0, int.MaxValue, ErrorMessage = "SortOrderInvalid")]
    public int SortOrder { get; set; }
}

public sealed class VariantRequest
{
    [Required(ErrorMessage = "SkuRequired")]
    [StringLength(100, ErrorMessage = "SkuLength")]
    public string Sku { get; set; } = "";
    [StringLength(100, ErrorMessage = "BarcodeLength")]
    public string? Barcode { get; set; }
    public bool IsActive { get; set; } = true;
    [Required(ErrorMessage = "VariantOptionsInvalid")]
    [MaxLength(20, ErrorMessage = "VariantOptionsInvalid")]
    public Guid[] AttributeValueIds { get; set; } = [];
}
