namespace Ecommerce.Domain.Enums;

/// <summary>
/// Status of one Company's part of an Order on its way to our warehouse. The Admin consolidates all parts
/// and ships one package to the Customer (the Order's own Shipped/Delivered status).
/// </summary>
public enum ShipmentStatus
{
    Pending = 1,
    Preparing = 2,
    SentToWarehouse = 3,
    ReceivedAtWarehouse = 4,
    Cancelled = 5
}
