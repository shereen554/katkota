using Ecommerce.Application.Common;
using Ecommerce.Domain.Chat;
using Ecommerce.Domain.Common;

namespace Ecommerce.Application.Chat;

public enum ChatTargetType { Order = 1, SheinRequest = 2 }

/// <summary>What a conversation is about. Key is the Order id (Guid text) or the SHEIN request id.</summary>
public sealed record ChatTargetKey(ChatTargetType Type, Guid? OrderId, int? SheinRequestId)
{
    public static ChatTargetKey ForOrder(Guid id) => new(ChatTargetType.Order, id, null);
    public static ChatTargetKey ForShein(int id) => new(ChatTargetType.SheinRequest, null, id);
}

/// <summary>The Order or SHEIN request found for a conversation, with the Customer phone for WhatsApp.</summary>
public sealed record ChatTarget(ChatTargetKey Key, Guid CustomerId, string Reference, string? CustomerPhone);

public sealed record ChatMessageView(Guid Id, ChatSender Sender, ChatMessageKind Kind, string? Text, string? ImageUrl,
    decimal? QuoteUnitPrice, decimal? QuoteTotal, decimal? QuoteDeposit, DateTime? QuoteExpiresAt, DateTime CreatedAt);

/// <summary>
/// One conversation page. conversationId is null until the first message. Poll with after = the newest createdAt
/// you have; load older messages with before = the oldest createdAt you have.
/// </summary>
public sealed record ChatThreadView(Guid? ConversationId, ChatTargetType TargetType, Guid? OrderId, int? SheinRequestId,
    string Reference, bool IsClosed, IReadOnlyList<ChatMessageView> Messages);

public sealed record ConversationSummaryView(Guid Id, ChatTargetType TargetType, Guid? OrderId, int? SheinRequestId,
    string Reference, Guid CustomerId, string? CustomerEmail, bool IsClosed, DateTime? LastMessageAt,
    ChatSender? LastSender, string? LastMessagePreview, int UnreadCount, bool NeedsReply);

public sealed record ConversationFilter(bool NeedsReply, bool? Closed, string? Search);

/// <summary>A conversation row with the last message text (the unread count comes from the counters).</summary>
public sealed record ConversationRow(Conversation Conversation, string? LastText);

/// <summary>Fixed chat setting (appsettings Chat:WhatsAppOnAdminReply). Off by default; decision still open.</summary>
public sealed record ChatSettings(bool WhatsAppOnAdminReply);

public interface IChatStore
{
    Task<ChatTarget?> FindTargetAsync(ChatTargetKey key, Guid? customerId, CancellationToken ct);
    Task<Conversation?> FindConversationAsync(ChatTargetKey key, bool tracking, CancellationToken ct);
    Task<Conversation?> FindConversationByIdAsync(Guid id, CancellationToken ct);
    /// <summary>Atomically adds 1 to the reader's unread counter (SQL UPDATE ... SET x = x + 1).</summary>
    Task IncrementUnreadAsync(Guid conversationId, bool forAdmin, CancellationToken ct);
    /// <summary>Sets the reader's counter to 0 and the read time; writes nothing when there is nothing unread.</summary>
    Task MarkReadAsync(Guid conversationId, bool forAdmin, DateTime now, CancellationToken ct);
    Task<IReadOnlyList<ChatMessage>> ListMessagesAsync(Guid conversationId, DateTime? after, DateTime? before, int take, CancellationToken ct);
    /// <summary>Customer inbox when customerId is set (unread = Admin/System messages); otherwise the Admin inbox.</summary>
    Task<IReadOnlyList<ConversationRow>> ListConversationsAsync(Guid? customerId, ConversationFilter filter, int skip, int take, CancellationToken ct);
    Task<int> UnreadCountAsync(Guid? customerId, CancellationToken ct);
    Task<IReadOnlyDictionary<Guid, string?>> UserEmailsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task<IReadOnlyList<Guid>> AdminUserIdsAsync(CancellationToken ct);
    void AddConversation(Conversation conversation);
    void AddMessage(ChatMessage message);
    void AddNotification(Notification notification);
    /// <summary>Throws <see cref="DuplicateValueException"/> when another request created the same conversation.</summary>
    Task SaveAsync(CancellationToken ct);
}
