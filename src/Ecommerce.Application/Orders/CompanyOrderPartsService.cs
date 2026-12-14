using Ecommerce.Application.Common;
using Ecommerce.Domain.Enums;
using Ecommerce.Domain.Orders;
using static Ecommerce.Application.Orders.OrderRules;

namespace Ecommerce.Application.Orders;

/// <summary>
/// A Company's view of its parts of confirmed Orders (Notion section 9): only its own items, never Customer data.
/// The Company prepares and sends the part to our warehouse, explains delays and reports item problems.
/// The Admin can do the same through these endpoints (as for all Company-scoped operations).
/// </summary>
public sealed class CompanyOrderPartsService(IOrderStore store, OrderNotifier notifier, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>Parts of Orders the Admin has confirmed (Pending Orders are not shown to Companies).</summary>
    public async Task<IReadOnlyList<OrderPartListView>> ListAsync(int companyId, ShipmentStatus? status, bool late,
        int skip, int take, CancellationToken ct)
    {
        var now = Now;
        return (await store.ListPartsAsync(new(companyId, status, late, true), now, skip, take, ct))
            .Select(p => OrderViews.PartListItem(p, now)).ToArray();
    }

    public async Task<Outcome<OrderPartListView>> GetAsync(int companyId, Guid partId, CancellationToken ct) =>
        await Find(companyId, partId, ct) is { } part
            ? Outcome<OrderPartListView>.Success(OrderViews.PartListItem(part, Now)) : PartNotFound<OrderPartListView>();

    /// <summary>Preparing, or SentToWarehouse (with optional carrier and tracking number).</summary>
    public async Task<Outcome<OrderPartListView>> UpdateStatusAsync(int companyId, Guid partId, PartStatusInput x,
        Guid? userId, CancellationToken ct)
    {
        if (x.Status is not (ShipmentStatus.Preparing or ShipmentStatus.SentToWarehouse))
            return Fail<OrderPartListView>(FailureKind.Invalid, "invalid_part_status", "OrderPartStatusInvalid");
        if (await Find(companyId, partId, ct) is not { } part) return PartNotFound<OrderPartListView>();
        if (!OrderViews.IsActiveOrder(part.Order) || part.Status is not (ShipmentStatus.Pending or ShipmentStatus.Preparing)
            || (x.Status == ShipmentStatus.Preparing && part.Status == ShipmentStatus.Preparing))
            return InvalidStatus<OrderPartListView>();
        if (x.Status == ShipmentStatus.SentToWarehouse && HasOpenProblems(part))
            return Fail<OrderPartListView>(FailureKind.Conflict, "part_has_open_problems", "OrderPartHasOpenProblems");

        var now = Now;
        part.Status = x.Status;
        if (x.Status == ShipmentStatus.SentToWarehouse)
        {
            part.SentAt = now;
            part.CarrierName = Optional(x.CarrierName);
            part.TrackingNumber = Optional(x.TrackingNumber);
        }
        PartHistory(store, part, userId, x.Note);
        StartProcessing(store, part.Order, userId);
        await store.SaveAsync(ct);
        return Outcome<OrderPartListView>.Success(OrderViews.PartListItem(part, now));
    }

    public async Task<Outcome<OrderPartListView>> ReportDelayAsync(int? companyId, Guid partId, DelayInput x, Guid? userId, CancellationToken ct)
    {
        if (await Find(companyId, partId, ct) is not { } part) return PartNotFound<OrderPartListView>();
        var now = Now;
        var result = OrderRules.ReportDelay(store, part, x, userId, now);
        if (result.Error is { } e) return Outcome<OrderPartListView>.Fail(e.Kind, e.Code, e.MessageKey);
        await store.SaveAsync(ct);
        return Outcome<OrderPartListView>.Success(OrderViews.PartListItem(part, now));
    }

    public async Task<Outcome<OrderPartListView>> ReportProblemAsync(int? companyId, Guid partId, Guid itemId,
        ItemProblemInput x, Guid? userId, CancellationToken ct)
    {
        if (await Find(companyId, partId, ct) is not { } part) return PartNotFound<OrderPartListView>();
        var now = Now;
        var result = OrderRules.ReportProblem(store, notifier, part, itemId, x, userId, now);
        if (result.Error is { } e) return Outcome<OrderPartListView>.Fail(e.Kind, e.Code, e.MessageKey);
        await store.SaveAsync(ct);
        await notifier.FlushAsync(ct);
        return Outcome<OrderPartListView>.Success(OrderViews.PartListItem(part, now));
    }

    /// <summary>The item is available again (e.g. restocked); it goes back to Active.</summary>
    public async Task<Outcome<OrderPartListView>> ResolveProblemAsync(int? companyId, Guid partId, Guid itemId,
        Guid? userId, CancellationToken ct)
    {
        if (await Find(companyId, partId, ct) is not { } part) return PartNotFound<OrderPartListView>();
        var result = OrderRules.ResolveProblem(store, part, itemId, userId);
        if (result.Error is { } e) return Outcome<OrderPartListView>.Fail(e.Kind, e.Code, e.MessageKey);
        await store.SaveAsync(ct);
        return Outcome<OrderPartListView>.Success(OrderViews.PartListItem(part, Now));
    }

    /// <summary>A Company only finds parts of its own confirmed Orders; null companyId = Admin (any part).</summary>
    private async Task<Shipment?> Find(int? companyId, Guid partId, CancellationToken ct) =>
        await store.FindPartAsync(partId, companyId, ct) is { } part && (companyId is null || part.Order.Status != OrderStatus.Pending)
            ? part : null;
}
