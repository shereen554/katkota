using Ecommerce.Domain.Common;

namespace Ecommerce.Domain.Chat;

public enum ChatSender
{
    Customer = 1,
    Admin = 2,
    /// <summary>Written by the system, e.g. a SHEIN quote card.</summary>
    System = 3
}

public enum ChatMessageKind
{
    Text = 1,
    /// <summary>A SHEIN quote; the Customer accepts or rejects it with the SHEIN request endpoints.</summary>
    SheinQuote = 2
}

/// <summary>
/// One Customer–Admin conversation about one regular Order or one SHEIN request (Notion sections 9 and 15.5).
/// Created with its first message. Open by default; the Admin can close it (read-only) and reopen it.
/// </summary>
public class Conversation : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Guid? OrderId { get; set; }
    public int? SheinRequestId { get; set; }
    /// <summary>Order number or SHEIN request number shown in lists.</summary>
    public string Reference { get; set; } = null!;

    public bool IsClosed { get; set; }
    public DateTime? ClosedAt { get; set; }

    public DateTime? LastMessageAt { get; set; }
    public ChatSender? LastSender { get; set; }
    public DateTime? CustomerLastReadAt { get; set; }
    /// <summary>Shared by all Admins: any Admin reading the conversation marks it read.</summary>
    public DateTime? AdminLastReadAt { get; set; }

    /// <summary>
    /// Unread counters kept on the conversation (a counter cache), so unread badges never count every message.
    /// AdminUnreadCount = Customer messages no Admin has read; CustomerUnreadCount = Admin/System messages.
    /// </summary>
    public int AdminUnreadCount { get; set; }
    public int CustomerUnreadCount { get; set; }

    public List<ChatMessage> Messages { get; set; } = [];
}

public class ChatMessage : BaseEntity
{
    public Guid ConversationId { get; set; }
    public ChatSender Sender { get; set; }
    public Guid? SenderUserId { get; set; }
    public ChatMessageKind Kind { get; set; } = ChatMessageKind.Text;
    public string? Text { get; set; }
    /// <summary>An https image link (no upload yet).</summary>
    public string? ImageUrl { get; set; }

    // SHEIN quote card values, copied when the quote was sent (later quotes add new cards).
    public decimal? QuoteUnitPrice { get; set; }
    public decimal? QuoteTotal { get; set; }
    public decimal? QuoteDeposit { get; set; }
    public DateTime? QuoteExpiresAt { get; set; }
}
