using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Ecommerce.API.Contracts;

public sealed class DeliveryZoneRequest
{
    [Description("Governorate name, e.g. Cairo. Unique, up to 100 characters.")]
    [Required(ErrorMessage = "DeliveryZoneInvalid")]
    [StringLength(100, ErrorMessage = "DeliveryZoneInvalid")]
    public string Name { get; set; } = "";

    [Description("Delivery fee for regular Orders to this governorate (0 or more, up to 2 decimals).")]
    [Required(ErrorMessage = "DeliveryZoneInvalid")]
    public decimal? Fee { get; set; }

    [Description("Inactive governorates are hidden from Customers; addresses using them cannot check out.")]
    public bool IsActive { get; set; } = true;
}

public sealed class DeliverySettingsRequest
{
    [Description("Items total from which delivery is free (greater than 0). Send null to switch free delivery off.")]
    public decimal? FreeDeliveryThreshold { get; set; }
}
