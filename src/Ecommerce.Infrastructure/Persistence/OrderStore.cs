using System.Data;
using Ecommerce.Application.Common;
using Ecommerce.Application.Orders;
using Ecommerce.Domain.Common;
using Ecommerce.Domain.Customers;
using Ecommerce.Domain.Enums;
using Ecommerce.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ecommerce.Infrastructure.Persistence;

public sealed class OrderStore(EcommerceDbContext db) : IOrderStore
{
    public async Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken ct) =>
        new Transaction(await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct));

    public async Task<bool> TryReserveStockAsync(int companyId, Guid variantId, int quantity, DateTime now, CancellationToken ct) =>
        await db.CompanyVariantOffers
            .Where(o => o.CompanyId == companyId && o.ProductVariantId == variantId && o.StockQuantity >= quantity)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.StockQuantity, o => o.StockQuantity - quantity)
                // Same rule as CompanyVariantOffer.SetStock: the checkout that takes the last unit starts the
                // out-of-stock period.
                .SetProperty(o => o.OutOfStockSince,
                    o => o.StockQuantity == quantity ? (DateTime?)now : o.OutOfStockSince), ct) == 1;

    public Task<Address?> FindAddressAsync(Guid userId, Guid addressId, CancellationToken ct) =>
        db.Addresses.AsNoTracking().Include(x => x.DeliveryZone)
            .SingleOrDefaultAsync(x => x.UserId == userId && x.Id == addressId, ct);

    // Not composed with LINQ: SQL Server does not allow NEXT VALUE FOR inside the subquery EF would generate.
    public async Task<long> NextOrderNumberAsync(CancellationToken ct) =>
        (await db.Database.SqlQueryRaw<long>("SELECT NEXT VALUE FOR dbo.OrderNumbers AS [Value]").ToListAsync(ct)).Single();

    public void AddOrder(Order order) => db.Orders.Add(order);

    public Task ReturnStockAsync(int companyId, Guid variantId, int quantity, CancellationToken ct) =>
        db.CompanyVariantOffers
            .Where(o => o.CompanyId == companyId && o.ProductVariantId == variantId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.StockQuantity, o => o.StockQuantity + quantity)
                .SetProperty(o => o.OutOfStockSince, o => quantity > 0 ? null : o.OutOfStockSince), ct);

    private IQueryable<Order> Orders(bool tracking) =>
        (tracking ? db.Orders : db.Orders.AsNoTracking())
            .Include(o => o.Items).Include(o => o.ShippingAddress).Include(o => o.Payment)
            .Include(o => o.Shipments).ThenInclude(s => s.Company)
            .Include(o => o.StatusHistory)
            .AsSplitQuery();

    public Task<Order?> FindOrderAsync(Guid orderId, Guid? userId, bool tracking, CancellationToken ct) =>
        Orders(tracking).SingleOrDefaultAsync(o => o.Id == orderId && (userId == null || o.UserId == userId), ct);

    public async Task<IReadOnlyList<Order>> ListOrdersAsync(Guid? userId, OrderFilter f, DateTime now, int skip, int take, CancellationToken ct)
    {
        var query = db.Orders.AsNoTracking()
            .Include(o => o.Items).Include(o => o.ShippingAddress).Include(o => o.Payment)
            .Include(o => o.Shipments).ThenInclude(s => s.Company)
            .AsSplitQuery().AsQueryable();
        if (userId is { } u) query = query.Where(o => o.UserId == u);
        if (f.Status is { } s) query = query.Where(o => o.Status == s);
        if (f.From is { } from) query = query.Where(o => o.CreatedAt >= from);
        if (f.To is { } to) query = query.Where(o => o.CreatedAt < to);
        if (f.Search is { Length: > 0 } search) query = query.Where(o => o.OrderNumber.Contains(search));
        if (f.Late)
            query = query.Where(o => (o.Status == OrderStatus.Confirmed || o.Status == OrderStatus.Processing) &&
                o.Shipments.Any(p => (p.Status == ShipmentStatus.Pending || p.Status == ShipmentStatus.Preparing ||
                    p.Status == ShipmentStatus.SentToWarehouse) && p.DueAt < now));
        return await query.OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id).Skip(skip).Take(take).ToListAsync(ct);
    }

    private IQueryable<Shipment> Parts() =>
        db.Shipments
            .Include(s => s.Company)
            .Include(s => s.Order).ThenInclude(o => o.Items)
            .Include(s => s.Order).ThenInclude(o => o.Shipments)
            .Include(s => s.Order).ThenInclude(o => o.Payment)
            .Include(s => s.Order).ThenInclude(o => o.ShippingAddress)
            .AsSplitQuery();

    public Task<Shipment?> FindPartAsync(Guid partId, int? companyId, CancellationToken ct) =>
        Parts().SingleOrDefaultAsync(s => s.Id == partId && (companyId == null || s.CompanyId == companyId), ct);

    private static IQueryable<Shipment> LateParts(IQueryable<Shipment> q, DateTime now) => q.Where(p =>
        (p.Order.Status == OrderStatus.Confirmed || p.Order.Status == OrderStatus.Processing) &&
        (p.Status == ShipmentStatus.Pending || p.Status == ShipmentStatus.Preparing || p.Status == ShipmentStatus.SentToWarehouse) &&
        p.DueAt < now);

    public async Task<IReadOnlyList<Shipment>> ListPartsAsync(OrderPartFilter f, DateTime now, int skip, int take, CancellationToken ct)
    {
        var query = Parts().AsNoTrackingWithIdentityResolution();
        if (f.CompanyId is { } c) query = query.Where(p => p.CompanyId == c);
        if (f.Status is { } s) query = query.Where(p => p.Status == s);
        if (f.ConfirmedOrdersOnly) query = query.Where(p => p.Order.Status != OrderStatus.Pending);
        if (f.Late)
            return await LateParts(query, now).OrderBy(p => p.DueAt).ThenBy(p => p.Reference).Skip(skip).Take(take).ToListAsync(ct);
        return await query.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Reference).Skip(skip).Take(take).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Shipment>> ListLateUnnotifiedPartsAsync(DateTime now, int take, CancellationToken ct) =>
        await LateParts(Parts(), now).Where(p => p.LateNotifiedAt == null).OrderBy(p => p.DueAt).Take(take).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, string?>> UserEmailsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        ids.Count == 0
            ? new Dictionary<Guid, string?>()
            : await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Email, ct);

    public async Task<IReadOnlyList<Guid>> AdminUserIdsAsync(CancellationToken ct) =>
        await (from ur in db.UserRoles
               join r in db.Roles on ur.RoleId equals r.Id
               join u in db.Users on ur.UserId equals u.Id
               where r.NormalizedName == "ADMIN" && u.IsActive
               select ur.UserId).Distinct().ToListAsync(ct);

    public async Task<IReadOnlyList<Guid>> CompanyUserIdsAsync(int companyId, CancellationToken ct) =>
        await db.CompanyUsers.Where(x => x.CompanyId == companyId).Select(x => x.UserId).Distinct().ToListAsync(ct);

    public void AddHistory(OrderStatusHistory entry) => db.OrderStatusHistory.Add(entry);
    public void AddNotification(Notification notification) => db.Notifications.Add(notification);
    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    private sealed class Transaction(IDbContextTransaction transaction) : IApplicationTransaction
    {
        public Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);
        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}

public sealed class NotificationStore(EcommerceDbContext db) : INotificationStore
{
    public async Task<IReadOnlyList<Notification>> ListAsync(Guid userId, bool unreadOnly, int skip, int take, CancellationToken ct) =>
        await db.Notifications.AsNoTracking().Where(n => n.UserId == userId && (!unreadOnly || n.ReadAt == null))
            .OrderByDescending(n => n.CreatedAt).Skip(skip).Take(take).ToListAsync(ct);

    public Task<int> UnreadCountAsync(Guid userId, CancellationToken ct) =>
        db.Notifications.CountAsync(n => n.UserId == userId && n.ReadAt == null, ct);

    public Task<Notification?> FindAsync(Guid userId, Guid id, CancellationToken ct) =>
        db.Notifications.SingleOrDefaultAsync(n => n.UserId == userId && n.Id == id, ct);

    public Task MarkAllReadAsync(Guid userId, DateTime now, CancellationToken ct) =>
        db.Notifications.Where(n => n.UserId == userId && n.ReadAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, now).SetProperty(n => n.UpdatedAt, now), ct);

    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
