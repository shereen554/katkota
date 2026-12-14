using Ecommerce.Domain.Enums;

namespace Ecommerce.Domain.Common;

/// <summary>
/// An in-app notification for one user. The text is built in the reader's language from the type and the
/// stored values, so only data is stored here.
/// </summary>
public class Notification : BaseEntity
{
    public Guid UserId { get; set; }
    public NotificationType Type { get; set; }
    public Guid? OrderId { get; set; }
    public Guid? OrderItemId { get; set; }
    /// <summary>Order number or part reference shown in the message.</summary>
    public string? Reference { get; set; }
    public string? ProductName { get; set; }
    public DateTime? ReadAt { get; set; }
}
