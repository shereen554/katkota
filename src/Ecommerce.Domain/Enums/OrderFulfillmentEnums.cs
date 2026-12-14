namespace Ecommerce.Domain.Enums;

/// <summary>Why a Company's part is late. Other requires a note.</summary>
public enum DelayReason
{
    OutOfStock = 1,
    SupplierDelay = 2,
    CarrierDelay = 3,
    CompanyNotResponding = 4,
    Other = 5
}

/// <summary>State of one Order line.</summary>
public enum OrderItemStatus
{
    Active = 1,
    /// <summary>The Company reported a problem; waiting for the Customer to choose.</summary>
    ProblemReported = 2,
    /// <summary>The Customer chose to wait for this item.</summary>
    CustomerWaiting = 3,
    /// <summary>Removed from the Order (by the Customer's choice); not counted in the totals.</summary>
    Removed = 4
}

public enum OrderItemProblem
{
    OutOfStock = 1,
    Damaged = 2,
    Other = 3
}

public enum CustomerItemDecision
{
    Wait = 1,
    Remove = 2
}

public enum NotificationType
{
    ItemProblem = 1,
    OrderPartLate = 2,
    OrderShipped = 3,
    OrderCancelled = 4,
    /// <summary>A new chat message on an Order or SHEIN request.</summary>
    NewMessage = 5
}
