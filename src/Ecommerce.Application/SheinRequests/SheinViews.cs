using Ecommerce.Domain.SheinRequests;

namespace Ecommerce.Application.SheinRequests;

internal static class SheinViews
{
    public static SheinCountryView Country(SheinCountry x) =>
        new(x.Id, x.Name, x.CurrencyCode, x.ExchangeRate, x.IsActive, x.CreatedAt, x.UpdatedAt);

    public static SheinCountryPublicView PublicCountry(SheinCountry x) => new(x.Id, x.Name, x.CurrencyCode);

    private static IReadOnlyList<string> Images(SheinRequest x) =>
        x.Images.OrderBy(i => i.SortOrder).Select(i => i.Url).ToArray();

    private static decimal? ItemsTotal(SheinRequest x) => x.UnitPrice * x.Quantity;
    private static decimal? Remaining(SheinRequest x) => x.Total is { } total ? total - (x.DepositPaid ?? 0) : null;

    private static SheinAddressView? Address(SheinDeliveryAddress? a) => a is null ? null :
        new(a.FullName, a.Phone, a.Country, a.City, a.Area, a.Street, a.Building, a.Floor, a.Apartment);

    public static SheinCustomerRequestView Customer(SheinRequest x) => new(x.Id, PublicCountry(x.Country),
        x.ProductUrl, Images(x), x.Size, x.Color, x.Quantity, x.Notes, x.ContactName, x.ContactPhone, x.Status,
        x.UnitPrice, ItemsTotal(x), x.LocalShippingFee, x.Total, x.DepositRequired, x.DepositPaid, Remaining(x),
        x.QuoteExpiresAt, Address(x.DeliveryAddress), x.FailureReason, x.RefundStatus, x.CreatedAt, x.UpdatedAt);

    public static SheinAdminRequestView Admin(SheinRequest x, string? email, decimal? shippingPerItem) => new(x.Id,
        x.CustomerId, email, Country(x.Country), x.ProductUrl, Images(x), x.Size, x.Color, x.Quantity, x.Notes,
        x.ContactName, x.ContactPhone, x.Status, x.SheinUnitPrice, x.QuoteExchangeRate, x.UnitPrice, ItemsTotal(x),
        x.LocalShippingFee, x.Total, x.DepositRequired, x.DepositPaid, Remaining(x), x.DepositPaidAt,
        x.DepositPaymentMethod, x.DepositNote, x.QuotedAt, x.QuoteExpiresAt, x.ConfirmedAt, Address(x.DeliveryAddress),
        x.BatchId, x.Batch?.OrderedAt, x.ArrivedAt, x.DeliveredAt,
        shippingPerItem is { } perItem ? Math.Round(perItem * x.Quantity, 2, MidpointRounding.AwayFromZero) : null,
        x.FailureReason, x.FailureNote, x.FailedAt, x.RefundStatus, x.RefundedAt, x.RefundNote, x.CreatedAt, x.UpdatedAt);

    /// <summary>
    /// Shipping is split equally per item across every request in the batch (failed ones too: they were shipped).
    /// Revenue counts only requests that did not fail, because a failed request's deposit is refunded in full.
    /// Local shipping is collected from the Customer and passed to the local carrier, so it is shown but not profit.
    /// </summary>
    public static SheinBatchFinancials Financials(SheinBatch b)
    {
        var items = b.Requests.Sum(r => r.Quantity);
        var expected = b.Requests.Sum(r => (r.SheinUnitPrice ?? 0) * r.Quantity);
        var kept = b.Requests.Where(r => r.Status != SheinRequestStatus.Failed).ToArray();
        var revenue = kept.Sum(r => (r.UnitPrice ?? 0) * r.Quantity);
        var localShipping = kept.Sum(r => r.LocalShippingFee ?? 0);
        var perItem = ShippingPerItem(b.TotalShipping, items);
        decimal? cost = b.TotalPaidToShein is { } paid && b.TotalShipping is { } ship
            ? Math.Round((paid + ship) * b.ExchangeRate, 2, MidpointRounding.AwayFromZero) : null;
        return new(items, expected, b.TotalPaidToShein, b.TotalPaidToShein - expected, b.TotalShipping, perItem,
            cost, revenue, localShipping, revenue - cost);
    }

    /// <summary>The batch shipping split equally per item.</summary>
    public static decimal? ShippingPerItem(decimal? totalShipping, int items) =>
        totalShipping is { } shipping && items > 0 ? Math.Round(shipping / items, 4) : null;

    public static SheinBatchView Batch(SheinBatch b) => new(b.Id, PublicCountry(b.Country), b.CurrencyCode,
        b.ExchangeRate, b.OrderedAt, b.SheinOrderNumber, b.Notes, b.ArrivedAt, b.Requests.Count, Financials(b),
        b.CreatedAt, b.UpdatedAt);
}
