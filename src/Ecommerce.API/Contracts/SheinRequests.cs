using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Ecommerce.Domain.SheinRequests;

namespace Ecommerce.API.Contracts;

public sealed class SheinCountryRequest
{
    [Description("Country name, e.g. UAE. Unique, maximum 100 characters.")]
    [Required(ErrorMessage = "SheinCountryInvalid")]
    [StringLength(100, ErrorMessage = "SheinCountryInvalid")]
    public string Name { get; set; } = "";

    [Description("3-letter currency code of this SHEIN store, e.g. AED, SAR, USD.")]
    [Required(ErrorMessage = "SheinCountryInvalid")]
    [StringLength(3, MinimumLength = 3, ErrorMessage = "SheinCountryInvalid")]
    public string CurrencyCode { get; set; } = "";

    [Description("Current rate: local currency (EGP) for 1 unit of the currency, e.g. 13.5. Up to 6 decimals. Used to check new quotes and as the default rate of new batches; old quotes and batches keep their own rate.")]
    [Required(ErrorMessage = "SheinCountryInvalid")]
    public decimal? ExchangeRate { get; set; }

    [Description("Inactive countries are hidden from Customers and cannot receive new requests.")]
    public bool IsActive { get; set; } = true;
}

public sealed class CreateSheinRequest
{
    [Description("SHEIN country (from GET /api/shein/countries). The whole request is bought from this country's store.")]
    [Range(1, int.MaxValue, ErrorMessage = "SheinRequestInvalid")]
    public int CountryId { get; set; }

    [Description("Product link on SHEIN (https only). Stored as text; the system never opens it.")]
    [Required(ErrorMessage = "SheinProductUrlInvalid")]
    [StringLength(2000, ErrorMessage = "SheinProductUrlInvalid")]
    public string ProductUrl { get; set; } = "";

    [Description("1 to 5 https image links of the product.")]
    [Required(ErrorMessage = "SheinImagesInvalid")]
    public List<string> ImageUrls { get; set; } = [];

    [StringLength(50, ErrorMessage = "SheinRequestInvalid")]
    public string? Size { get; set; }

    [StringLength(50, ErrorMessage = "SheinRequestInvalid")]
    public string? Color { get; set; }

    [Range(1, 1000, ErrorMessage = "SheinRequestInvalid")]
    public int Quantity { get; set; } = 1;

    [StringLength(1000, ErrorMessage = "SheinRequestInvalid")]
    public string? Notes { get; set; }

    [Required(ErrorMessage = "SheinRequestInvalid")]
    [StringLength(200, ErrorMessage = "SheinRequestInvalid")]
    public string ContactName { get; set; } = "";

    [Required(ErrorMessage = "SheinRequestInvalid")]
    [StringLength(30, MinimumLength = 7, ErrorMessage = "AddressPhoneInvalid")]
    [RegularExpression(@"^\+?[0-9][0-9 \-]*$", ErrorMessage = "AddressPhoneInvalid")]
    public string ContactPhone { get; set; } = "";
}

public sealed class AcceptSheinQuoteRequest
{
    [Description("One of my saved addresses (GET /api/addresses). It is copied into the request.")]
    [Required(ErrorMessage = "AddressNotFound")]
    public Guid? AddressId { get; set; }
}

public sealed class SheinQuoteRequest
{
    [Description("Price of ONE item on SHEIN, in the request country's currency.")]
    [Required(ErrorMessage = "SheinQuoteInvalid")]
    public decimal? SheinUnitPrice { get; set; }

    [Description("Price of ONE item for the Customer, in local currency. Must be greater than sheinUnitPrice x the country's current exchange rate (400 price_below_cost).")]
    [Required(ErrorMessage = "SheinQuoteInvalid")]
    public decimal? UnitPrice { get; set; }

    [Description("Local delivery fee for this request, paid by the Customer (0 or more). Added to the total.")]
    public decimal LocalShippingFee { get; set; }

    [Description("Required deposit. Required when the deposit mode is Manual; must be omitted in Percentage mode (calculated from the total).")]
    public decimal? Deposit { get; set; }

    [Description("Until when the Customer can accept this quote (must be in the future).")]
    [Required(ErrorMessage = "SheinQuoteInvalid")]
    public DateTimeOffset? QuoteExpiresAt { get; set; }
}

public sealed class SheinDepositPaymentRequest
{
    [Description("Deposit amount actually paid (greater than 0, not above the total). Paid outside the system; this only records it.")]
    [Required(ErrorMessage = "SheinDepositPaymentInvalid")]
    public decimal? Amount { get; set; }

    [Description("When it was paid; defaults to now. Cannot be in the future.")]
    public DateTimeOffset? PaidAt { get; set; }

    [StringLength(100, ErrorMessage = "SheinDepositPaymentInvalid")]
    public string? PaymentMethod { get; set; }

    [StringLength(500, ErrorMessage = "SheinDepositPaymentInvalid")]
    public string? Note { get; set; }
}

public sealed class SheinFailRequest
{
    [Description("NotArrived, WrongOrDamaged or BatchProblem.")]
    [Required(ErrorMessage = "SheinFailureInvalid")]
    public SheinFailureReason? Reason { get; set; }

    [StringLength(1000, ErrorMessage = "SheinFailureInvalid")]
    public string? Note { get; set; }
}

public sealed class SheinRefundRequest
{
    [Description("When the deposit was refunded; defaults to now. Cannot be in the future.")]
    public DateTimeOffset? RefundedAt { get; set; }

    [StringLength(500, ErrorMessage = "SheinRefundInvalid")]
    public string? Note { get; set; }
}

public sealed class CreateSheinBatchRequest
{
    [Description("Requests to buy now: all Confirmed, deposit paid, not in another batch, and from the same country.")]
    [Required(ErrorMessage = "SheinBatchInvalid")]
    public List<int> RequestIds { get; set; } = [];

    [Description("When it was ordered from SHEIN; defaults to now.")]
    public DateTimeOffset? OrderedAt { get; set; }

    [StringLength(100, ErrorMessage = "SheinBatchInvalid")]
    public string? SheinOrderNumber { get; set; }

    [StringLength(1000, ErrorMessage = "SheinBatchInvalid")]
    public string? Notes { get; set; }

    [Description("Rate for the whole batch (local currency for 1 unit of the batch currency). Defaults to the country's current rate.")]
    public decimal? ExchangeRate { get; set; }

    [Description("Total actually paid to SHEIN for the whole batch, in the batch currency. Can be entered later.")]
    public decimal? TotalPaidToShein { get; set; }

    [Description("Total international shipping for the whole batch, in the batch currency. Split equally per item. Can be entered later.")]
    public decimal? TotalShipping { get; set; }
}

public sealed class SheinBatchCostsRequest
{
    [Required(ErrorMessage = "SheinBatchInvalid")]
    public decimal? ExchangeRate { get; set; }
    public decimal? TotalPaidToShein { get; set; }
    public decimal? TotalShipping { get; set; }

    [StringLength(100, ErrorMessage = "SheinBatchInvalid")]
    public string? SheinOrderNumber { get; set; }

    [StringLength(1000, ErrorMessage = "SheinBatchInvalid")]
    public string? Notes { get; set; }
}

public sealed class SheinBatchArrivedRequest
{
    [Description("Arrival date; defaults to now. Not before the order date, not in the future.")]
    public DateTimeOffset? ArrivedAt { get; set; }
}
