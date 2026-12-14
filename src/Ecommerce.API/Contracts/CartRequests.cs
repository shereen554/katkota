using System.ComponentModel.DataAnnotations;

namespace Ecommerce.API.Contracts;

public sealed class AddCartItemRequest
{
    [Required(ErrorMessage = "CartOfferRequired")]
    public Guid? ProductVariantId { get; set; }
    [Required(ErrorMessage = "CartOfferRequired")]
    [Range(1, int.MaxValue, ErrorMessage = "CartOfferRequired")]
    public int? CompanyId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "CartQuantityInvalid")]
    public int Quantity { get; set; } = 1;
}

public sealed class UpdateCartItemRequest
{
    [Required(ErrorMessage = "CartQuantityInvalid")]
    [Range(1, int.MaxValue, ErrorMessage = "CartQuantityInvalid")]
    public int? Quantity { get; set; }
}
