using Ecommerce.Application.Common;
using Ecommerce.Domain.Enums;
using Ecommerce.Domain.Orders;
using static Ecommerce.Application.Orders.OrderRules;

namespace Ecommerce.Application.Orders;

/// <summary>
/// Admin side of Orders. Companies send their parts to our warehouse; the Admin receives them, then ships one
/// package to the Customer. Flow: Pending → Confirmed (parts get due dates) → Processing → Shipped → Delivered.
/// </summary>
public sealed class AdminOrdersService(IOrderStore store, OrderNotifier notifier, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<IReadOnlyList<AdminOrderSummaryView>> ListAsync(OrderFilter filter, int skip, int take, CancellationToken ct)
    {
        var now = Now;
        // Arabic-Indic digits and case do not matter in the order number search.
        filter = filter with { Search = Catalog.ArabicSearch.NormalizeOrNull(filter.Search) };
        var orders = await store.ListOrdersAsync(null, filter, now, skip, take, ct);
        var emails = await store.UserEmailsAsync(orders.Select(o => o.UserId).Distinct().ToArray(), ct);
        return orders.Select(o => OrderViews.Summary(o, emails.GetValueOrDefault(o.UserId), now)).ToArray();
    }

    public async Task<Outcome<AdminOrderView>> GetAsync(Guid orderId, CancellationToken ct) =>
        await store.FindOrderAsync(orderId, null, false, ct) is { } o ? await View(o, ct) : OrderNotFound<AdminOrderView>();

    /// <summary>Confirm a Pending Order. Each Company part is due after that Company's preparation days.</summary>
    public async Task<Outcome<AdminOrderView>> ConfirmAsync(Guid orderId, Guid? adminId, CancellationToken ct)
    {
        if (await store.FindOrderAsync(orderId, null, true, ct) is not { } order) return OrderNotFound<AdminOrderView>();
        if (order.Status != OrderStatus.Pending) return InvalidStatus<AdminOrderView>();
        var now = Now;
        order.Status = OrderStatus.Confirmed;
        order.ConfirmedAt = now;
        foreach (var part in order.Shipments.Where(s => s.Status != ShipmentStatus.Cancelled))
            part.DueAt = now.AddDays(part.Company.PreparationDays);
        OrderHistory(store, order, adminId, null);
        await store.SaveAsync(ct);
        return await View(order, ct);
    }

    /// <summary>Cancel before shipping. Stock of items not removed is returned to the Company offers.</summary>
    public async Task<Outcome<AdminOrderView>> CancelAsync(Guid orderId, string? note, Guid? adminId, CancellationToken ct)
    {
        await using var tx = await store.BeginTransactionAsync(ct);
        if (await store.FindOrderAsync(orderId, null, true, ct) is not { } order) return OrderNotFound<AdminOrderView>();
        if (order.Status is not (OrderStatus.Pending or OrderStatus.Confirmed or OrderStatus.Processing))
            return InvalidStatus<AdminOrderView>();
        await CancelCoreAsync(store, order, adminId, note, Now, ct);
        notifier.Cancelled(order);
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        await notifier.FlushAsync(ct);
        return await View(order, ct);
    }

    internal static async Task CancelCoreAsync(IOrderStore store, Order order, Guid? userId, string? note, DateTime now, CancellationToken ct)
    {
        foreach (var item in order.Items.Where(i => i.Status != OrderItemStatus.Removed))
            await store.ReturnStockAsync(item.CompanyId, item.ProductVariantId, item.Quantity, ct);
        foreach (var part in order.Shipments.Where(s => s.Status != ShipmentStatus.Cancelled))
        {
            part.Status = ShipmentStatus.Cancelled;
            PartHistory(store, part, userId, null);
        }
        order.Status = OrderStatus.Cancelled;
        order.CancelledAt = now;
        OrderHistory(store, order, userId, note);
    }

    /// <summary>Ship one package to the Customer once every remaining part was received at the warehouse.</summary>
    public async Task<Outcome<AdminOrderView>> ShipAsync(Guid orderId, ShipOrderInput x, Guid? adminId, CancellationToken ct)
    {
        if (await store.FindOrderAsync(orderId, null, true, ct) is not { } order) return OrderNotFound<AdminOrderView>();
        if (!OrderViews.IsActiveOrder(order)) return InvalidStatus<AdminOrderView>();
        var parts = order.Shipments.Where(s => s.Status != ShipmentStatus.Cancelled).ToArray();
        if (parts.Length == 0 || parts.Any(s => s.Status != ShipmentStatus.ReceivedAtWarehouse))
            return Fail<AdminOrderView>(FailureKind.Conflict, "parts_not_received", "OrderPartsNotReceived");
        order.Status = OrderStatus.Shipped;
        order.ShippedAt = Now;
        order.CarrierName = Optional(x.CarrierName);
        order.TrackingNumber = Optional(x.TrackingNumber);
        OrderHistory(store, order, adminId, null);
        notifier.Shipped(order);
        await store.SaveAsync(ct);
        await notifier.FlushAsync(ct);
        return await View(order, ct);
    }

    /// <summary>Delivered and the cash collected: the COD payment becomes Paid.</summary>
    public async Task<Outcome<AdminOrderView>> DeliverAsync(Guid orderId, Guid? adminId, CancellationToken ct)
    {
        if (await store.FindOrderAsync(orderId, null, true, ct) is not { } order) return OrderNotFound<AdminOrderView>();
        if (order.Status != OrderStatus.Shipped) return InvalidStatus<AdminOrderView>();
        var now = Now;
        order.Status = OrderStatus.Delivered;
        order.DeliveredAt = now;
        if (order.Payment is { } payment)
        {
            payment.Status = PaymentStatus.Paid;
            payment.PaidAt = now;
        }
        OrderHistory(store, order, adminId, null);
        await store.SaveAsync(ct);
        return await View(order, ct);
    }

    // ---------- parts (warehouse) ----------

    /// <summary>All parts, newest due date problems first when filtering late ones. Admin late list.</summary>
    public async Task<IReadOnlyList<OrderPartListView>> ListPartsAsync(OrderPartFilter filter, int skip, int take, CancellationToken ct)
    {
        var now = Now;
        return (await store.ListPartsAsync(filter, now, skip, take, ct)).Select(p => OrderViews.PartListItem(p, now)).ToArray();
    }

    /// <summary>The package of this part arrived at our warehouse.</summary>
    public async Task<Outcome<OrderPartListView>> ReceivePartAsync(Guid partId, Guid? adminId, CancellationToken ct)
    {
        if (await store.FindPartAsync(partId, null, ct) is not { } part) return PartNotFound<OrderPartListView>();
        if (!OrderViews.IsActiveOrder(part.Order) || !part.IsOpen) return InvalidStatus<OrderPartListView>();
        if (HasOpenProblems(part))
            return Fail<OrderPartListView>(FailureKind.Conflict, "part_has_open_problems", "OrderPartHasOpenProblems");
        var now = Now;
        part.Status = ShipmentStatus.ReceivedAtWarehouse;
        part.ReceivedAt = now;
        part.SentAt ??= now;
        PartHistory(store, part, adminId, null);
        StartProcessing(store, part.Order, adminId);
        await store.SaveAsync(ct);
        return Outcome<OrderPartListView>.Success(OrderViews.PartListItem(part, now));
    }

    /// <summary>
    /// Run periodically: notify each late part's Company users and all Admins once (in-app).
    /// Returns how many parts were notified.
    /// </summary>
    public async Task<int> NotifyLatePartsAsync(CancellationToken ct)
    {
        var now = Now;
        var parts = await store.ListLateUnnotifiedPartsAsync(now, 200, ct);
        foreach (var part in parts)
        {
            await notifier.PartLateAsync(part, ct);
            part.LateNotifiedAt = now;
        }
        if (parts.Count > 0) await store.SaveAsync(ct);
        return parts.Count;
    }

    private async Task<Outcome<AdminOrderView>> View(Order o, CancellationToken ct)
    {
        var emails = await store.UserEmailsAsync([o.UserId], ct);
        return Outcome<AdminOrderView>.Success(OrderViews.Admin(o, emails.GetValueOrDefault(o.UserId), Now));
    }
}
