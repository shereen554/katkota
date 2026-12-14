using Ecommerce.Application.Common;

namespace Ecommerce.Application.Orders;

/// <summary>The signed-in user's in-app notifications (any role). The frontend polls the list.</summary>
public sealed class NotificationsService(INotificationStore store, TimeProvider clock)
{
    public async Task<IReadOnlyList<NotificationView>> ListAsync(Guid userId, bool unreadOnly, int skip, int take, CancellationToken ct) =>
        (await store.ListAsync(userId, unreadOnly, skip, take, ct))
            .Select(x => new NotificationView(x.Id, x.Type, x.OrderId, x.OrderItemId, x.Reference, x.ProductName, x.CreatedAt, x.ReadAt))
            .ToArray();

    public Task<int> UnreadCountAsync(Guid userId, CancellationToken ct) => store.UnreadCountAsync(userId, ct);

    public async Task<Outcome<bool>> MarkReadAsync(Guid userId, Guid id, CancellationToken ct)
    {
        if (await store.FindAsync(userId, id, ct) is not { } n)
            return Outcome<bool>.Fail(FailureKind.NotFound, "notification_not_found", "NotificationNotFound");
        n.ReadAt ??= clock.GetUtcNow().UtcDateTime;
        await store.SaveAsync(ct);
        return Outcome<bool>.Success(true);
    }

    public Task MarkAllReadAsync(Guid userId, CancellationToken ct) =>
        store.MarkAllReadAsync(userId, clock.GetUtcNow().UtcDateTime, ct);
}
