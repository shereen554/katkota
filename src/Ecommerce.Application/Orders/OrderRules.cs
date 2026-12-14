using Ecommerce.Application.Common;
using Ecommerce.Domain.Enums;
using Ecommerce.Domain.Orders;

namespace Ecommerce.Application.Orders;

/// <summary>Order rules shared by the Customer, Company and Admin use cases.</summary>
internal static class OrderRules
{
    public static Outcome<T> Fail<T>(FailureKind kind, string code, string key) => Outcome<T>.Fail(kind, code, key);
    public static Outcome<T> OrderNotFound<T>() => Fail<T>(FailureKind.NotFound, "order_not_found", "OrderNotFound");
    public static Outcome<T> PartNotFound<T>() => Fail<T>(FailureKind.NotFound, "order_part_not_found", "OrderPartNotFound");
    public static Outcome<T> ItemNotFound<T>() => Fail<T>(FailureKind.NotFound, "order_item_not_found", "OrderItemNotFound");
    public static Outcome<T> InvalidStatus<T>() => Fail<T>(FailureKind.Conflict, "invalid_order_status", "OrderInvalidStatus");

    public static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static void OrderHistory(IOrderStore store, Order order, Guid? userId, string? note) =>
        store.AddHistory(new OrderStatusHistory
        {
            OrderId = order.Id, OrderStatus = order.Status, ChangedByUserId = userId, Note = Optional(note)
        });

    public static void PartHistory(IOrderStore store, Shipment part, Guid? userId, string? note, DelayReason? delay = null) =>
        store.AddHistory(new OrderStatusHistory
        {
            OrderId = part.OrderId, ShipmentId = part.Id, ShipmentStatus = part.Status, DelayReason = delay,
            ChangedByUserId = userId, Note = Optional(note)
        });

    /// <summary>The first work on any part moves a Confirmed Order to Processing.</summary>
    public static void StartProcessing(IOrderStore store, Order order, Guid? userId)
    {
        if (order.Status != OrderStatus.Confirmed) return;
        order.Status = OrderStatus.Processing;
        OrderHistory(store, order, userId, null);
    }

    public static bool HasOpenProblems(Shipment part) =>
        part.Order.Items.Any(i => i.CompanyId == part.CompanyId &&
            i.Status is OrderItemStatus.ProblemReported or OrderItemStatus.CustomerWaiting);

    /// <summary>Delay report by the Company or the Admin while the part is still open.</summary>
    public static Outcome<bool> ReportDelay(IOrderStore store, Shipment part, DelayInput x, Guid? userId, DateTime now)
    {
        if (!Enum.IsDefined(x.Reason) || (x.Reason == DelayReason.Other && Optional(x.Note) is null))
            return Fail<bool>(FailureKind.Invalid, "invalid_delay", "OrderDelayInvalid");
        if (!OrderViews.IsActiveOrder(part.Order) || !part.IsOpen) return InvalidStatus<bool>();
        part.DelayReason = x.Reason;
        part.DelayNote = Optional(x.Note);
        part.DelayReportedAt = now;
        PartHistory(store, part, userId, x.Note, x.Reason);
        return Outcome<bool>.Success(true);
    }

    /// <summary>The Company (or Admin) reports a problem with one item; the Customer then chooses.</summary>
    public static Outcome<bool> ReportProblem(IOrderStore store, OrderNotifier notifier, Shipment part, Guid itemId,
        ItemProblemInput x, Guid? userId, DateTime now)
    {
        if (!Enum.IsDefined(x.Problem) || (x.Problem == OrderItemProblem.Other && Optional(x.Note) is null))
            return Fail<bool>(FailureKind.Invalid, "invalid_item_problem", "OrderItemProblemInvalid");
        var item = part.Order.Items.FirstOrDefault(i => i.Id == itemId && i.CompanyId == part.CompanyId);
        if (item is null) return ItemNotFound<bool>();
        if (!OrderViews.IsActiveOrder(part.Order) || !part.IsOpen || item.Status != OrderItemStatus.Active)
            return InvalidStatus<bool>();
        item.Status = OrderItemStatus.ProblemReported;
        item.Problem = x.Problem;
        item.ProblemNote = Optional(x.Note);
        item.ProblemReportedAt = now;
        item.CustomerDecidedAt = null;
        PartHistory(store, part, userId, $"Item problem ({x.Problem}): {item.ProductName}. {Optional(x.Note)}");
        notifier.ItemProblem(part.Order, item);
        return Outcome<bool>.Success(true);
    }

    public static Outcome<bool> ResolveProblem(IOrderStore store, Shipment part, Guid itemId, Guid? userId)
    {
        var item = part.Order.Items.FirstOrDefault(i => i.Id == itemId && i.CompanyId == part.CompanyId);
        if (item is null) return ItemNotFound<bool>();
        if (!OrderViews.IsActiveOrder(part.Order) ||
            item.Status is not (OrderItemStatus.ProblemReported or OrderItemStatus.CustomerWaiting))
            return InvalidStatus<bool>();
        item.Status = OrderItemStatus.Active;
        PartHistory(store, part, userId, $"Item problem resolved: {item.ProductName}");
        return Outcome<bool>.Success(true);
    }

    /// <summary>Recalculate totals after an item is removed; cancel empty parts and an empty Order.</summary>
    public static void Recalculate(IOrderStore store, Order order, Guid? userId, DateTime now)
    {
        order.Subtotal = order.Items.Where(i => i.Status != OrderItemStatus.Removed).Sum(i => i.Total);
        order.Total = order.Subtotal + order.ShippingCost;
        if (order.Payment is { } payment) payment.Amount = order.Total;

        foreach (var part in order.Shipments.Where(s => s.Status != ShipmentStatus.Cancelled))
        {
            if (order.Items.Any(i => i.CompanyId == part.CompanyId && i.Status != OrderItemStatus.Removed)) continue;
            part.Status = ShipmentStatus.Cancelled;
            PartHistory(store, part, userId, "All items removed");
        }

        if (order.Items.All(i => i.Status == OrderItemStatus.Removed))
        {
            order.Status = OrderStatus.Cancelled;
            order.CancelledAt = now;
            OrderHistory(store, order, userId, "All items removed");
        }
    }
}
