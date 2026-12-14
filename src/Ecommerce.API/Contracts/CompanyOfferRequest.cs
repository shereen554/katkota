using System.ComponentModel.DataAnnotations;

namespace Ecommerce.API.Contracts;

public sealed class CompanyOfferRequest
{
    [Range(0, 9999999999999999.99, ErrorMessage = "PriceInvalid")]
    public decimal Price { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "StockInvalid")]
    public int StockQuantity { get; set; }
    public bool IsActive { get; set; } = true;

    [System.ComponentModel.Description("Optional discounted price; must be greater than 0 and lower than Price. The discount percentage is calculated by the system. Omit it to remove the discount.")]
    public decimal? DiscountPrice { get; set; }

    [System.ComponentModel.Description("Optional discount start (ISO 8601 with offset). Omitted means the discount starts immediately.")]
    public DateTimeOffset? DiscountStartsAt { get; set; }

    [System.ComponentModel.Description("Optional discount end (ISO 8601 with offset). Omitted means the discount stays until removed.")]
    public DateTimeOffset? DiscountEndsAt { get; set; }
}
