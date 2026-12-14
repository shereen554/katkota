using Ecommerce.Domain.Common;

namespace Ecommerce.Domain.SheinRequests;

/// <summary>
/// A Customer's request to buy an item from SHEIN (Notion section 15). Separate from Cart and Orders.
/// Prices: <see cref="SheinUnitPrice"/> is in the country's currency; <see cref="UnitPrice"/> and
/// <see cref="LocalShippingFee"/> are what the Customer pays, in local currency.
/// </summary>
public class SheinRequest : IntEntity
{
    public Guid CustomerId { get; set; }
    public int CountryId { get; set; }

    public string ProductUrl { get; set; } = null!;
    public string? Size { get; set; }
    public string? Color { get; set; }
    public int Quantity { get; set; }
    public string? Notes { get; set; }
    public string ContactName { get; set; } = null!;
    public string ContactPhone { get; set; } = null!;

    public SheinRequestStatus Status { get; set; } = SheinRequestStatus.Submitted;

    // Quote (Admin only).
    public decimal? SheinUnitPrice { get; set; }
    public decimal? UnitPrice { get; set; }
    public decimal? LocalShippingFee { get; set; }
    public decimal? DepositRequired { get; set; }
    /// <summary>Exchange rate used to check the quote against the SHEIN price (a copy of the country rate then).</summary>
    public decimal? QuoteExchangeRate { get; set; }
    public DateTime? QuotedAt { get; set; }
    public DateTime? QuoteExpiresAt { get; set; }

    public DateTime? ConfirmedAt { get; set; }
    public SheinDeliveryAddress? DeliveryAddress { get; set; }
    public DateTime? RejectedAt { get; set; }
    public DateTime? CancelledAt { get; set; }

    // Deposit paid outside the system; the system only records it.
    public decimal? DepositPaid { get; set; }
    public DateTime? DepositPaidAt { get; set; }
    public string? DepositPaymentMethod { get; set; }
    public string? DepositNote { get; set; }

    public int? BatchId { get; set; }
    public DateTime? ArrivedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }

    public SheinFailureReason? FailureReason { get; set; }
    public string? FailureNote { get; set; }
    public DateTime? FailedAt { get; set; }
    public SheinRefundStatus? RefundStatus { get; set; }
    public DateTime? RefundedAt { get; set; }
    public string? RefundNote { get; set; }

    public SheinCountry Country { get; set; } = null!;
    public SheinBatch? Batch { get; set; }
    public List<SheinRequestImage> Images { get; set; } = [];

    /// <summary>What the Customer pays in total: items plus local shipping. Null before a quote.</summary>
    public decimal? Total => UnitPrice is { } unit ? unit * Quantity + (LocalShippingFee ?? 0) : null;
}

/// <summary>Delivery address copied when the Customer confirms; later address edits do not change it.</summary>
public class SheinDeliveryAddress
{
    public string FullName { get; set; } = null!;
    public string Phone { get; set; } = null!;
    public string Country { get; set; } = null!;
    public string City { get; set; } = null!;
    public string? Area { get; set; }
    public string Street { get; set; } = null!;
    public string? Building { get; set; }
    public string? Floor { get; set; }
    public string? Apartment { get; set; }
}

public class SheinRequestImage : BaseEntity
{
    public int RequestId { get; set; }
    public string Url { get; set; } = null!;
    public int SortOrder { get; set; }
}
