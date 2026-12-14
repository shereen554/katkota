using Ecommerce.Domain.SheinRequests;

namespace Ecommerce.Application.SheinRequests;

public sealed record SheinCountryInput(string Name, string CurrencyCode, decimal ExchangeRate, bool IsActive);
public sealed record SheinCountryView(int Id, string Name, string CurrencyCode, decimal ExchangeRate, bool IsActive,
    DateTime CreatedAt, DateTime? UpdatedAt);
public sealed record SheinCountryPublicView(int Id, string Name, string CurrencyCode);

public sealed record SheinRequestInput(int CountryId, string ProductUrl, IReadOnlyList<string> ImageUrls,
    string? Size, string? Color, int Quantity, string? Notes, string ContactName, string ContactPhone);

public sealed record SheinQuoteInput(decimal SheinUnitPrice, decimal UnitPrice, decimal LocalShippingFee,
    decimal? Deposit, DateTime QuoteExpiresAt);

public sealed record SheinDepositPaymentInput(decimal Amount, DateTime? PaidAt, string? PaymentMethod, string? Note);
public sealed record SheinFailureInput(SheinFailureReason Reason, string? Note);
public sealed record SheinRefundInput(DateTime? RefundedAt, string? Note);

public sealed record SheinRequestFilter(SheinRequestStatus? Status, int? BatchId, DateTime? From, DateTime? To);

public sealed record SheinAddressView(string FullName, string Phone, string Country, string City, string? Area,
    string Street, string? Building, string? Floor, string? Apartment);

/// <summary>What the Customer sees: no SHEIN cost, exchange rate or batch costs.</summary>
public sealed record SheinCustomerRequestView(int Id, SheinCountryPublicView Country, string ProductUrl,
    IReadOnlyList<string> ImageUrls, string? Size, string? Color, int Quantity, string? Notes, string ContactName,
    string ContactPhone, SheinRequestStatus Status, decimal? UnitPrice, decimal? ItemsTotal, decimal? LocalShippingFee,
    decimal? Total, decimal? DepositRequired, decimal? DepositPaid, decimal? Remaining, DateTime? QuoteExpiresAt,
    SheinAddressView? DeliveryAddress, SheinFailureReason? FailureReason, SheinRefundStatus? RefundStatus,
    DateTime CreatedAt, DateTime? UpdatedAt);

/// <summary>Admin view: everything, including SHEIN cost and this request's share of the batch shipping.</summary>
public sealed record SheinAdminRequestView(int Id, Guid CustomerId, string? CustomerEmail, SheinCountryView Country,
    string ProductUrl, IReadOnlyList<string> ImageUrls, string? Size, string? Color, int Quantity, string? Notes,
    string ContactName, string ContactPhone, SheinRequestStatus Status,
    decimal? SheinUnitPrice, decimal? QuoteExchangeRate, decimal? UnitPrice, decimal? ItemsTotal,
    decimal? LocalShippingFee, decimal? Total, decimal? DepositRequired, decimal? DepositPaid, decimal? Remaining,
    DateTime? DepositPaidAt, string? DepositPaymentMethod, string? DepositNote,
    DateTime? QuotedAt, DateTime? QuoteExpiresAt, DateTime? ConfirmedAt, SheinAddressView? DeliveryAddress,
    int? BatchId, DateTime? OrderedAt, DateTime? ArrivedAt, DateTime? DeliveredAt, decimal? ShippingShare,
    SheinFailureReason? FailureReason, string? FailureNote, DateTime? FailedAt,
    SheinRefundStatus? RefundStatus, DateTime? RefundedAt, string? RefundNote,
    DateTime CreatedAt, DateTime? UpdatedAt);

public sealed record SheinBatchInput(IReadOnlyList<int> RequestIds, DateTime? OrderedAt, string? SheinOrderNumber,
    string? Notes, decimal? ExchangeRate, decimal? TotalPaidToShein, decimal? TotalShipping);

public sealed record SheinBatchCostsInput(decimal ExchangeRate, decimal? TotalPaidToShein, decimal? TotalShipping,
    string? SheinOrderNumber, string? Notes);

/// <summary>
/// Batch money summary. Amounts in the batch currency: ExpectedSheinTotal, TotalPaidToShein, PaidDifference,
/// TotalShipping, ShippingPerItem. Local currency: CostLocal, Revenue, LocalShippingCollected, Profit.
/// </summary>
public sealed record SheinBatchFinancials(int ItemCount, decimal ExpectedSheinTotal, decimal? TotalPaidToShein,
    decimal? PaidDifference, decimal? TotalShipping, decimal? ShippingPerItem, decimal? CostLocal, decimal Revenue,
    decimal LocalShippingCollected, decimal? Profit);

public sealed record SheinBatchView(int Id, SheinCountryPublicView Country, string CurrencyCode, decimal ExchangeRate,
    DateTime OrderedAt, string? SheinOrderNumber, string? Notes, DateTime? ArrivedAt, int RequestCount,
    SheinBatchFinancials Financials, DateTime CreatedAt, DateTime? UpdatedAt);

public sealed record SheinBatchDetailsView(SheinBatchView Batch, IReadOnlyList<SheinAdminRequestView> Requests);
