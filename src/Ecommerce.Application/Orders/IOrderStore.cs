using Ecommerce.Application.Common;
using Ecommerce.Domain.Common;
using Ecommerce.Domain.Customers;
using Ecommerce.Domain.Orders;

namespace Ecommerce.Application.Orders;

public interface IOrderStore
{
    /// <summary>
    /// Read-committed transaction for all-or-nothing writes. Conflicts are caught by row versions
    /// (optimistic concurrency) and stock by <see cref="TryReserveStockAsync"/>, not by long locks.
    /// </summary>
    Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken ct);

    Task<Address?> FindAddressAsync(Guid userId, Guid addressId, CancellationToken ct);
    Task<long> NextOrderNumberAsync(CancellationToken ct);
    void AddOrder(Order order);
    /// <summary>
    /// Atomic conditional update: subtracts the quantity only if enough stock is left (one SQL UPDATE ... WHERE
    /// StockQuantity >= quantity). Returns false when another checkout took the stock first.
    /// </summary>
    Task<bool> TryReserveStockAsync(int companyId, Guid variantId, int quantity, DateTime now, CancellationToken ct);
    /// <summary>Adds the quantity back to the Company offer, if the offer still exists.</summary>
    Task ReturnStockAsync(int companyId, Guid variantId, int quantity, CancellationToken ct);

    /// <summary>Order with Items, ShippingAddress, Payment, Shipments (with Company) and StatusHistory.</summary>
    Task<Order?> FindOrderAsync(Guid orderId, Guid? userId, bool tracking, CancellationToken ct);
    Task<IReadOnlyList<Order>> ListOrdersAsync(Guid? userId, OrderFilter filter, DateTime utcNow, int skip, int take, CancellationToken ct);

    /// <summary>Part with Company and its Order (Items, Shipments, Payment, ShippingAddress) loaded.</summary>
    Task<Shipment?> FindPartAsync(Guid partId, int? companyId, CancellationToken ct);
    Task<IReadOnlyList<Shipment>> ListPartsAsync(OrderPartFilter filter, DateTime utcNow, int skip, int take, CancellationToken ct);
    /// <summary>Late open parts of confirmed/processing Orders that were not notified yet (tracked).</summary>
    Task<IReadOnlyList<Shipment>> ListLateUnnotifiedPartsAsync(DateTime utcNow, int take, CancellationToken ct);

    Task<IReadOnlyDictionary<Guid, string?>> UserEmailsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct);
    Task<IReadOnlyList<Guid>> AdminUserIdsAsync(CancellationToken ct);
    Task<IReadOnlyList<Guid>> CompanyUserIdsAsync(int companyId, CancellationToken ct);

    void AddHistory(OrderStatusHistory entry);
    void AddNotification(Notification notification);
    Task SaveAsync(CancellationToken ct);
}

public interface INotificationStore
{
    Task<IReadOnlyList<Notification>> ListAsync(Guid userId, bool unreadOnly, int skip, int take, CancellationToken ct);
    Task<int> UnreadCountAsync(Guid userId, CancellationToken ct);
    Task<Notification?> FindAsync(Guid userId, Guid id, CancellationToken ct);
    Task MarkAllReadAsync(Guid userId, DateTime utcNow, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
}

/// <summary>Sends a WhatsApp template message. The adapter decides the provider (or only logs it).</summary>
public interface IWhatsAppSender
{
    Task SendAsync(string phone, string template, IReadOnlyList<string> parameters, CancellationToken ct);
}
