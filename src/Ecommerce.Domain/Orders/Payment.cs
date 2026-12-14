using Ecommerce.Domain.Common;
using Ecommerce.Domain.Enums;

namespace Ecommerce.Domain.Orders;

public class Payment : BaseEntity
{
    public Guid OrderId { get; set; }

    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public decimal Amount { get; set; }

    public string? GatewayName { get; set; }
    public string? GatewayTransactionId { get; set; }

    public DateTime? PaidAt { get; set; }

    public Order Order { get; set; } = null!;
}
