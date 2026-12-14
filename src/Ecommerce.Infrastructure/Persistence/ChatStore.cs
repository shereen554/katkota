using Ecommerce.Application.Chat;
using Ecommerce.Application.Common;
using Ecommerce.Domain.Chat;
using Ecommerce.Domain.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Infrastructure.Persistence;

public sealed class ChatStore(EcommerceDbContext db) : IChatStore
{
    public async Task<ChatTarget?> FindTargetAsync(ChatTargetKey key, Guid? customerId, CancellationToken ct)
    {
        if (key.OrderId is { } orderId)
            return await db.Orders.AsNoTracking()
                .Where(o => o.Id == orderId && (customerId == null || o.UserId == customerId))
                .Select(o => new ChatTarget(key, o.UserId, o.OrderNumber, o.ShippingAddress.Phone))
                .SingleOrDefaultAsync(ct);
        if (key.SheinRequestId is { } requestId)
            return await db.SheinRequests.AsNoTracking()
                .Where(r => r.Id == requestId && (customerId == null || r.CustomerId == customerId))
                .Select(r => new ChatTarget(key, r.CustomerId, "SHEIN-" + r.Id, r.ContactPhone))
                .SingleOrDefaultAsync(ct);
        return null;
    }

    public Task<Conversation?> FindConversationAsync(ChatTargetKey key, bool tracking, CancellationToken ct) =>
        (tracking ? db.Conversations : db.Conversations.AsNoTracking()).SingleOrDefaultAsync(c =>
            (key.OrderId != null && c.OrderId == key.OrderId) ||
            (key.SheinRequestId != null && c.SheinRequestId == key.SheinRequestId), ct);

    public Task<Conversation?> FindConversationByIdAsync(Guid id, CancellationToken ct) =>
        db.Conversations.SingleOrDefaultAsync(c => c.Id == id, ct);

    public Task IncrementUnreadAsync(Guid conversationId, bool forAdmin, CancellationToken ct) => forAdmin
        ? db.Conversations.Where(c => c.Id == conversationId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.AdminUnreadCount, c => c.AdminUnreadCount + 1), ct)
        : db.Conversations.Where(c => c.Id == conversationId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.CustomerUnreadCount, c => c.CustomerUnreadCount + 1), ct);

    public Task MarkReadAsync(Guid conversationId, bool forAdmin, DateTime now, CancellationToken ct) => forAdmin
        ? db.Conversations.Where(c => c.Id == conversationId && c.AdminUnreadCount > 0)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.AdminUnreadCount, 0).SetProperty(c => c.AdminLastReadAt, now), ct)
        : db.Conversations.Where(c => c.Id == conversationId && c.CustomerUnreadCount > 0)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.CustomerUnreadCount, 0).SetProperty(c => c.CustomerLastReadAt, now), ct);

    public async Task<IReadOnlyList<ChatMessage>> ListMessagesAsync(Guid conversationId, DateTime? after, DateTime? before,
        int take, CancellationToken ct)
    {
        var query = db.ChatMessages.AsNoTracking().Where(m => m.ConversationId == conversationId);
        if (after is { } a)
            return await query.Where(m => m.CreatedAt > a).OrderBy(m => m.CreatedAt).ThenBy(m => m.Id).Take(take).ToListAsync(ct);
        if (before is { } b) query = query.Where(m => m.CreatedAt < b);
        // Newest page, returned oldest first for display.
        var page = await query.OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id).Take(take).ToListAsync(ct);
        page.Reverse();
        return page;
    }

    public async Task<IReadOnlyList<ConversationRow>> ListConversationsAsync(Guid? customerId, ConversationFilter f,
        int skip, int take, CancellationToken ct)
    {
        var query = db.Conversations.AsNoTracking().Where(c => c.LastMessageAt != null);
        if (customerId is { } cid) query = query.Where(c => c.CustomerId == cid);
        if (f.NeedsReply) query = query.Where(c => !c.IsClosed && c.LastSender == ChatSender.Customer);
        if (f.Closed is { } closed) query = query.Where(c => c.IsClosed == closed);
        if (f.Search is { Length: > 0 } s) query = query.Where(c => c.Reference.Contains(s));
        var rows = await query.OrderByDescending(c => c.LastMessageAt).ThenBy(c => c.Id).Skip(skip).Take(take)
            .Select(c => new { c, Last = c.Messages.OrderByDescending(m => m.CreatedAt).Select(m => m.Text).FirstOrDefault() })
            .ToListAsync(ct);
        return rows.Select(r => new ConversationRow(r.c, r.Last)).ToArray();
    }

    // Sums the counters of conversations that have unread messages only (filtered indexes), never the messages.
    public Task<int> UnreadCountAsync(Guid? customerId, CancellationToken ct) => customerId is { } cid
        ? db.Conversations.Where(c => c.CustomerId == cid && c.CustomerUnreadCount > 0).SumAsync(c => c.CustomerUnreadCount, ct)
        : db.Conversations.Where(c => c.AdminUnreadCount > 0).SumAsync(c => c.AdminUnreadCount, ct);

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

    public void AddConversation(Conversation conversation) => db.Conversations.Add(conversation);
    public void AddMessage(ChatMessage message) => db.ChatMessages.Add(message);
    public void AddNotification(Notification notification) => db.Notifications.Add(notification);

    public async Task SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
        { throw new DuplicateValueException(); }
    }
}
