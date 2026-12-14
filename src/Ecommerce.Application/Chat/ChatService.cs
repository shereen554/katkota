using Ecommerce.Application.Common;
using Ecommerce.Application.Orders;
using Ecommerce.Domain.Chat;
using Ecommerce.Domain.Common;
using Ecommerce.Domain.Enums;
using Ecommerce.Domain.SheinRequests;

namespace Ecommerce.Application.Chat;

/// <summary>
/// Customer–Admin chat per regular Order and per SHEIN request (Notion sections 9 and 15.5). Text and an https
/// image link; no real-time push (clients poll). Conversations stay open; the Admin may close and reopen them.
/// Companies are not part of the chat.
/// </summary>
public sealed class ChatService(IChatStore store, IWhatsAppSender whatsApp, ChatSettings settings, TimeProvider clock)
{
    public const int MaxTextLength = 2000;
    public const string AdminReplyTemplate = "chat_admin_reply";

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>Messages of one conversation (newest page, or newer/older than a time). Marks it read for the reader.</summary>
    public async Task<Outcome<ChatThreadView>> GetThreadAsync(ChatTargetKey key, Guid? customerId, DateTime? after,
        DateTime? before, int take, CancellationToken ct)
    {
        if (await store.FindTargetAsync(key, customerId, ct) is not { } target) return TargetNotFound<ChatThreadView>(key);
        var conversation = await store.FindConversationAsync(key, false, ct);
        if (conversation is null)
            return Outcome<ChatThreadView>.Success(new(null, key.Type, key.OrderId, key.SheinRequestId, target.Reference, false, []));

        var messages = await store.ListMessagesAsync(conversation.Id, after, before, take, ct);
        // Polling an already-read conversation writes nothing.
        var unread = customerId is null ? conversation.AdminUnreadCount : conversation.CustomerUnreadCount;
        if (unread > 0) await store.MarkReadAsync(conversation.Id, customerId is null, Now, ct);
        return Outcome<ChatThreadView>.Success(Thread(conversation, messages));
    }

    /// <summary>Send a message as the Customer (customerId set) or as an Admin (customerId null).</summary>
    public async Task<Outcome<ChatMessageView>> SendAsync(ChatTargetKey key, Guid? customerId, Guid senderUserId,
        string? text, string? imageUrl, CancellationToken ct)
    {
        text = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        imageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
        if ((text is null && imageUrl is null) || text?.Length > MaxTextLength)
            return Fail<ChatMessageView>(FailureKind.Invalid, "invalid_message", "ChatMessageInvalid");
        if (imageUrl is not null && !IsHttps(imageUrl))
            return Fail<ChatMessageView>(FailureKind.Invalid, "invalid_image_url", "ChatImageUrlInvalid");
        if (await store.FindTargetAsync(key, customerId, ct) is not { } target) return TargetNotFound<ChatMessageView>(key);

        var now = Now;
        var conversation = await GetOrCreateAsync(target, ct);
        var isNew = conversation.LastMessageAt is null && conversation.CreatedAt == default;
        if (conversation.IsClosed) return Fail<ChatMessageView>(FailureKind.Conflict, "conversation_closed", "ChatConversationClosed");

        var sender = customerId is null ? ChatSender.Admin : ChatSender.Customer;
        var message = new ChatMessage
        {
            ConversationId = conversation.Id, Sender = sender, SenderUserId = senderUserId, Text = text, ImageUrl = imageUrl
        };
        store.AddMessage(message);
        var startsNewTurn = conversation.LastSender != sender;
        Touch(conversation, sender, now);
        if (sender == ChatSender.Customer) conversation.CustomerLastReadAt = now; else conversation.AdminLastReadAt = now;
        // The sender has read everything; the other side gets one more unread message.
        if (sender == ChatSender.Customer) conversation.CustomerUnreadCount = 0; else conversation.AdminUnreadCount = 0;
        if (isNew)
        {
            if (sender == ChatSender.Customer) conversation.AdminUnreadCount = 1; else conversation.CustomerUnreadCount = 1;
        }

        // One notification per turn (not per message), so a burst of messages does not flood the other side.
        if (startsNewTurn)
        {
            var recipients = sender == ChatSender.Customer ? await store.AdminUserIdsAsync(ct) : [target.CustomerId];
            foreach (var userId in recipients)
                store.AddNotification(new Notification
                {
                    UserId = userId, Type = NotificationType.NewMessage, OrderId = key.OrderId, Reference = target.Reference
                });
        }

        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException)
        { return Fail<ChatMessageView>(FailureKind.Conflict, "chat_conflict", "ChatConflict"); }
        // Atomic increment, so two messages sent at the same moment are both counted.
        if (!isNew) await store.IncrementUnreadAsync(conversation.Id, sender == ChatSender.Customer, ct);

        if (sender == ChatSender.Admin && startsNewTurn && settings.WhatsAppOnAdminReply && target.CustomerPhone is { } phone)
            await whatsApp.SendAsync(phone, AdminReplyTemplate, [target.Reference], ct);
        return Outcome<ChatMessageView>.Success(View(message));
    }

    /// <summary>Called when the Admin sends a SHEIN quote: adds a quote card to that request's conversation.</summary>
    public async Task PostSheinQuoteAsync(SheinRequest request, CancellationToken ct)
    {
        if (await store.FindTargetAsync(ChatTargetKey.ForShein(request.Id), null, ct) is not { } target) return;
        var conversation = await GetOrCreateAsync(target, ct);
        var isNew = conversation.LastMessageAt is null && conversation.CreatedAt == default;
        if (isNew) conversation.CustomerUnreadCount = 1;
        store.AddMessage(new ChatMessage
        {
            ConversationId = conversation.Id, Sender = ChatSender.System, Kind = ChatMessageKind.SheinQuote,
            QuoteUnitPrice = request.UnitPrice, QuoteTotal = request.Total, QuoteDeposit = request.DepositRequired,
            QuoteExpiresAt = request.QuoteExpiresAt
        });
        Touch(conversation, ChatSender.System, Now);
        await store.SaveAsync(ct);
        if (!isNew) await store.IncrementUnreadAsync(conversation.Id, false, ct);
    }

    public async Task<IReadOnlyList<ConversationSummaryView>> ListAsync(Guid? customerId, ConversationFilter filter,
        int skip, int take, CancellationToken ct)
    {
        filter = filter with { Search = Catalog.ArabicSearch.NormalizeOrNull(filter.Search) };
        var rows = await store.ListConversationsAsync(customerId, filter, skip, take, ct);
        var emails = customerId is null
            ? await store.UserEmailsAsync(rows.Select(r => r.Conversation.CustomerId).Distinct().ToArray(), ct)
            : new Dictionary<Guid, string?>();
        return rows.Select(r => Summary(r, emails.GetValueOrDefault(r.Conversation.CustomerId), customerId is null)).ToArray();
    }

    public Task<int> UnreadCountAsync(Guid? customerId, CancellationToken ct) => store.UnreadCountAsync(customerId, ct);

    /// <summary>Admin: close (read-only for both sides) or reopen a conversation.</summary>
    public async Task<Outcome<ConversationSummaryView>> SetClosedAsync(Guid conversationId, bool closed, CancellationToken ct)
    {
        if (await store.FindConversationByIdAsync(conversationId, ct) is not { } c)
            return Fail<ConversationSummaryView>(FailureKind.NotFound, "conversation_not_found", "ChatConversationNotFound");
        c.IsClosed = closed;
        c.ClosedAt = closed ? Now : null;
        await store.SaveAsync(ct);
        return Outcome<ConversationSummaryView>.Success(Summary(new(c, null), null, true));
    }

    private async Task<Conversation> GetOrCreateAsync(ChatTarget target, CancellationToken ct)
    {
        if (await store.FindConversationAsync(target.Key, true, ct) is { } existing) return existing;
        var created = new Conversation
        {
            CustomerId = target.CustomerId, OrderId = target.Key.OrderId, SheinRequestId = target.Key.SheinRequestId,
            Reference = target.Reference
        };
        store.AddConversation(created);
        return created;
    }

    private static void Touch(Conversation c, ChatSender sender, DateTime now)
    {
        c.LastMessageAt = now;
        c.LastSender = sender;
    }

    private static ChatThreadView Thread(Conversation c, IReadOnlyList<ChatMessage> messages) => new(c.Id,
        c.OrderId is null ? ChatTargetType.SheinRequest : ChatTargetType.Order, c.OrderId, c.SheinRequestId, c.Reference,
        c.IsClosed, messages.Select(View).ToArray());

    private static ChatMessageView View(ChatMessage m) => new(m.Id, m.Sender, m.Kind, m.Text, m.ImageUrl,
        m.QuoteUnitPrice, m.QuoteTotal, m.QuoteDeposit, m.QuoteExpiresAt, m.CreatedAt);

    private static ConversationSummaryView Summary(ConversationRow r, string? email, bool forAdmin)
    {
        var c = r.Conversation;
        var preview = r.LastText is { Length: > 120 } t ? t[..120] : r.LastText;
        return new(c.Id, c.OrderId is null ? ChatTargetType.SheinRequest : ChatTargetType.Order, c.OrderId,
            c.SheinRequestId, c.Reference, c.CustomerId, email, c.IsClosed, c.LastMessageAt, c.LastSender, preview,
            forAdmin ? c.AdminUnreadCount : c.CustomerUnreadCount,
            !c.IsClosed && c.LastSender == ChatSender.Customer);
    }

    private static bool IsHttps(string url) =>
        url.Length <= 2000 && Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;

    private static Outcome<T> Fail<T>(FailureKind kind, string code, string key) => Outcome<T>.Fail(kind, code, key);

    private static Outcome<T> TargetNotFound<T>(ChatTargetKey key) => key.Type == ChatTargetType.Order
        ? Fail<T>(FailureKind.NotFound, "order_not_found", "OrderNotFound")
        : Fail<T>(FailureKind.NotFound, "shein_request_not_found", "SheinRequestNotFound");
}
