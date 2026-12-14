using Ecommerce.Domain.Catalog;
using Ecommerce.Domain.Common;
using Ecommerce.Domain.Enums;

namespace Ecommerce.Domain.Orders;

public class OrderItem : BaseEntity
{
    public Guid OrderId { get; set; }
    public Guid ProductVariantId { get; set; }

    /// <summary>The Company whose offer was bought. UnitPrice is that offer's price at checkout.</summary>
    public int CompanyId { get; set; }

    // Historical snapshot fields
    public string ProductName { get; set; } = null!;
    public string? VariantDescription { get; set; }
    public string Sku { get; set; } = null!;
    public string CompanyName { get; set; } = null!;

    /// <summary>Price actually paid per unit (after any Company discount).</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>Price before the Company discount, or null when there was no discount. The percentage is calculated from both.</summary>
    public decimal? OriginalUnitPrice { get; set; }

    public int Quantity { get; set; }
    public decimal Total { get; set; }

    public OrderItemStatus Status { get; set; } = OrderItemStatus.Active;
    public OrderItemProblem? Problem { get; set; }
    public string? ProblemNote { get; set; }
    public DateTime? ProblemReportedAt { get; set; }
    public DateTime? CustomerDecidedAt { get; set; }

    public Order Order { get; set; } = null!;
    public ProductVariant ProductVariant { get; set; } = null!;
    public Company Company { get; set; } = null!;
}
