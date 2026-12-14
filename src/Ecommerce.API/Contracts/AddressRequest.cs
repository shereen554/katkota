using System.ComponentModel.DataAnnotations;

namespace Ecommerce.API.Contracts;

public sealed class AddressRequest
{
    [System.ComponentModel.Description("Optional label such as Home or Work, maximum 100 characters.")]
    [StringLength(100, ErrorMessage = "AddressTitleLength")]
    public string? Title { get; set; }

    [Required(ErrorMessage = "AddressRequiredFields")]
    [StringLength(200, ErrorMessage = "AddressFullNameLength")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "AddressRequiredFields")]
    [StringLength(30, MinimumLength = 7, ErrorMessage = "AddressPhoneInvalid")]
    [RegularExpression(@"^\+?[0-9][0-9 \-]*$", ErrorMessage = "AddressPhoneInvalid")]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "AddressRequiredFields")]
    [StringLength(100, ErrorMessage = "AddressFieldLength")]
    public string Country { get; set; } = "";

    [Required(ErrorMessage = "AddressRequiredFields")]
    [StringLength(100, ErrorMessage = "AddressFieldLength")]
    public string City { get; set; } = "";

    [StringLength(100, ErrorMessage = "AddressFieldLength")]
    public string? Area { get; set; }

    [Required(ErrorMessage = "AddressRequiredFields")]
    [StringLength(250, ErrorMessage = "AddressStreetLength")]
    public string Street { get; set; } = "";

    [StringLength(100, ErrorMessage = "AddressFieldLength")]
    public string? Building { get; set; }

    [StringLength(50, ErrorMessage = "AddressFieldLength")]
    public string? Floor { get; set; }

    [StringLength(50, ErrorMessage = "AddressFieldLength")]
    public string? Apartment { get; set; }

    [System.ComponentModel.Description("Governorate id from GET /api/delivery (zones). Required; it decides the delivery fee.")]
    [Required(ErrorMessage = "AddressDeliveryZoneInvalid")]
    [Range(1, int.MaxValue, ErrorMessage = "AddressDeliveryZoneInvalid")]
    public int? DeliveryZoneId { get; set; }

    [System.ComponentModel.Description("Make this the default address. The first address is always the default.")]
    public bool IsDefault { get; set; }
}
