using Ecommerce.Domain.Common;
using Ecommerce.Domain.Enums;
using Ecommerce.Domain.Orders;

namespace Ecommerce.Application.Orders;

/// <summary>
/// Creates in-app notifications (saved with the caller's changes) and sends WhatsApp messages to Customers
/// after the change is saved. WhatsApp template names are fixed here; the adapter maps them to the provider.
/// </summary>
public sealed class OrderNotifier(IOrderStore store, IWhatsAppSender whatsApp)
{
    public const string ItemProblemTemplate = "order_item_problem";
    public const string OrderShippedTemplate = "order_shipped";
    public const string OrderCancelledTemplate = "order_cancelled";

    private readonly List<(string phone, string template, string[] values)> pending = [];

    public void ItemProblem(Order order, OrderItem item)
    {
        Add(order.UserId, NotificationType.ItemProblem, order, item.Id, order.OrderNumber, item.ProductName);
        pending.Add((order.ShippingAddress.Phone, ItemProblemTemplate, [order.OrderNumber, item.ProductName]));
    }

    public void Shipped(Order order)
    {
        Add(order.UserId, NotificationType.OrderShipped, order, null, order.OrderNumber, null);
        pending.Add((order.ShippingAddress.Phone, OrderShippedTemplate,
            [order.OrderNumber, order.CarrierName ?? "", order.TrackingNumber ?? ""]));
    }

    public void Cancelled(Order order)
    {
        Add(order.UserId, NotificationType.OrderCancelled, order, null, order.OrderNumber, null);
        pending.Add((order.ShippingAddress.Phone, OrderCancelledTemplate, [order.OrderNumber]));
    }

    /// <summary>In-app only: the Company's users and all Admins.</summary>
    public async Task PartLateAsync(Shipment part, CancellationToken ct)
    {
        var users = (await store.CompanyUserIdsAsync(part.CompanyId, ct)).Concat(await store.AdminUserIdsAsync(ct)).Distinct();
        foreach (var userId in users)
            Add(userId, NotificationType.OrderPartLate, part.Order, null, part.Reference, null);
    }

    /// <summary>Call after the change is saved.</summary>
    public async Task FlushAsync(CancellationToken ct)
    {
        foreach (var (phone, template, values) in pending)
            await whatsApp.SendAsync(phone, template, values, ct);
        pending.Clear();
    }

    private void Add(Guid userId, NotificationType type, Order order, Guid? itemId, string reference, string? product) =>
        store.AddNotification(new Notification
        {
            UserId = userId, Type = type, OrderId = order.Id, OrderItemId = itemId, Reference = reference, ProductName = product
        });
}
