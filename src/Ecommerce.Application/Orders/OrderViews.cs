using Ecommerce.Domain.Catalog;
using Ecommerce.Domain.Enums;
using Ecommerce.Domain.Orders;

namespace Ecommerce.Application.Orders;

internal static class OrderViews
{
    public static bool IsActiveOrder(Order o) => o.Status is OrderStatus.Confirmed or OrderStatus.Processing;

    public static bool IsLate(Shipment p, DateTime now) => IsActiveOrder(p.Order) && p.IsLate(now);

    public static OrderItemView Item(OrderItem x) => new(x.Id, x.ProductVariantId, x.ProductName, x.VariantDescription,
        x.Sku, x.CompanyId, x.CompanyName, x.UnitPrice, x.OriginalUnitPrice,
        x.OriginalUnitPrice is { } original ? CompanyVariantOffer.CalculateDiscountPercent(original, x.UnitPrice) : null,
        x.Quantity, x.Total, x.Status, x.Problem, x.ProblemNote, x.ProblemReportedAt);

    private static IReadOnlyList<OrderItemView> Items(IEnumerable<OrderItem> items) =>
        items.OrderBy(x => x.CompanyName).ThenBy(x => x.ProductName).ThenBy(x => x.Id).Select(Item).ToArray();

    public static OrderAddressView Address(OrderAddress a) =>
        new(a.FullName, a.Phone, a.Country, a.Governorate, a.City, a.Area, a.Street, a.Building, a.Floor, a.Apartment);

    public static OrderPartView Part(Shipment p, DateTime now)
    {
        var late = IsLate(p, now);
        return new(p.Id, p.Reference, p.CompanyId, p.Company.Name, p.Status, p.CarrierName, p.TrackingNumber, p.DueAt,
            late, late ? Math.Round((now - p.DueAt!.Value).TotalHours, 1) : null, p.SentAt, p.ReceivedAt,
            p.DelayReason, p.DelayNote, p.DelayReportedAt, Items(p.Order.Items.Where(i => i.CompanyId == p.CompanyId)));
    }

    public static bool NeedsDecision(Order o) => o.Items.Any(i => i.Status == OrderItemStatus.ProblemReported);

    private static (int received, int total) Progress(Order o)
    {
        var parts = o.Shipments.Where(s => s.Status != ShipmentStatus.Cancelled).ToArray();
        return (parts.Count(s => s.Status == ShipmentStatus.ReceivedAtWarehouse), parts.Length);
    }

    public static CustomerOrderView Customer(Order o) => new(o.Id, o.OrderNumber, o.Status, o.Subtotal, o.ShippingCost,
        o.Total, o.Payment?.Method ?? PaymentMethod.CashOnDelivery, o.Payment?.Status ?? PaymentStatus.Pending, o.Notes,
        Address(o.ShippingAddress), Items(o.Items), NeedsDecision(o), o.CarrierName, o.TrackingNumber, o.CreatedAt,
        o.ConfirmedAt, o.ShippedAt, o.DeliveredAt, o.CancelledAt);

    public static AdminOrderSummaryView Summary(Order o, string? email, DateTime now)
    {
        var (received, total) = Progress(o);
        return new(o.Id, o.OrderNumber, o.UserId, email, o.Status, o.Total,
            o.Items.Where(i => i.Status != OrderItemStatus.Removed).Sum(i => i.Quantity), received, total,
            IsActiveOrder(o) && o.Shipments.Any(s => s.IsLate(now)), NeedsDecision(o), o.CreatedAt);
    }

    public static AdminOrderView Admin(Order o, string? email, DateTime now)
    {
        var (received, total) = Progress(o);
        var references = o.Shipments.ToDictionary(s => s.Id, s => s.Reference);
        return new(o.Id, o.OrderNumber, o.UserId, email, o.Status, o.Subtotal, o.ShippingCost, o.Total,
            o.Payment?.Method ?? PaymentMethod.CashOnDelivery, o.Payment?.Status ?? PaymentStatus.Pending, o.Notes,
            Address(o.ShippingAddress), Items(o.Items),
            o.Shipments.OrderBy(s => s.Reference).Select(s => Part(s, now)).ToArray(), received, total,
            IsActiveOrder(o) && o.Shipments.Any(s => s.IsLate(now)), o.CarrierName, o.TrackingNumber, o.CreatedAt,
            o.ConfirmedAt, o.ShippedAt, o.DeliveredAt, o.CancelledAt,
            o.StatusHistory.OrderBy(h => h.CreatedAt).Select(h => new OrderHistoryView(h.CreatedAt, h.OrderStatus,
                h.ShipmentId is { } sid ? references.GetValueOrDefault(sid) : null, h.ShipmentStatus, h.DelayReason,
                h.ChangedByUserId, h.Note)).ToArray());
    }

    public static OrderPartListView PartListItem(Shipment p, DateTime now) =>
        new(p.Order.OrderNumber, p.Order.Status, Part(p, now));

    /// <summary>A, B, ..., Z, AA, AB, ... for the n-th Company part (0-based).</summary>
    public static string Suffix(int index)
    {
        var s = "";
        for (index++; index > 0; index = (index - 1) / 26) s = (char)('A' + (index - 1) % 26) + s;
        return s;
    }
}
