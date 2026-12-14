using Ecommerce.Application.Common;
using Ecommerce.Domain.Customers;

namespace Ecommerce.Application.Customers;

public interface IAddressStore
{
    Task<IApplicationTransaction> BeginSerializableAsync(CancellationToken ct);
    Task<IReadOnlyList<Address>> ListAsync(Guid userId, bool tracking, CancellationToken ct);
    Task<Address?> FindAsync(Guid userId, Guid addressId, bool tracking, CancellationToken ct);
    /// <summary>The delivery zone when it exists, is not deleted and is active.</summary>
    Task<Ecommerce.Domain.Delivery.DeliveryZone?> FindActiveZoneAsync(int zoneId, CancellationToken ct);
    void Add(Address address);
    void Remove(Address address);
    Task SaveAsync(CancellationToken ct);
}
