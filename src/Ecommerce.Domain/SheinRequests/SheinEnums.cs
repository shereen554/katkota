namespace Ecommerce.Domain.SheinRequests;

/// <summary>SHEIN request lifecycle (Notion section 15.2).</summary>
public enum SheinRequestStatus
{
    Submitted = 1,
    Quoted = 2,
    Confirmed = 3,
    Rejected = 4,
    OrderedFromShein = 5,
    Arrived = 6,
    Delivered = 7,
    Cancelled = 8,
    Failed = 9
}

/// <summary>Why a request failed after it was ordered from SHEIN (Notion section 15.6).</summary>
public enum SheinFailureReason
{
    NotArrived = 1,
    WrongOrDamaged = 2,
    BatchProblem = 3
}

/// <summary>Deposit refund after a failure: it counts as refunded only once the refund is recorded.</summary>
public enum SheinRefundStatus
{
    Pending = 1,
    Refunded = 2
}
