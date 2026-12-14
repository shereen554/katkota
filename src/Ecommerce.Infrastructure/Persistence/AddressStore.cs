using System.Data;
using Ecommerce.Application.Common;
using Ecommerce.Application.Customers;
using Ecommerce.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ecommerce.Infrastructure.Persistence;

public sealed class AddressStore(EcommerceDbContext db) : IAddressStore
{
    public async Task<IApplicationTransaction> BeginSerializableAsync(CancellationToken ct) =>
        new Transaction(await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct));

    public async Task<IReadOnlyList<Address>> ListAsync(Guid userId, bool tracking, CancellationToken ct) =>
        await (tracking ? db.Addresses : db.Addresses.AsNoTracking()).Include(x => x.DeliveryZone)
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.IsDefault).ThenByDescending(x => x.CreatedAt)
            .ToListAsync(ct);

    public Task<Address?> FindAsync(Guid userId, Guid addressId, bool tracking, CancellationToken ct) =>
        (tracking ? db.Addresses : db.Addresses.AsNoTracking()).Include(x => x.DeliveryZone)
            .SingleOrDefaultAsync(x => x.UserId == userId && x.Id == addressId, ct);

    public Task<Ecommerce.Domain.Delivery.DeliveryZone?> FindActiveZoneAsync(int zoneId, CancellationToken ct) =>
        db.DeliveryZones.SingleOrDefaultAsync(z => z.Id == zoneId && z.IsActive, ct);

    public void Add(Address address) => db.Addresses.Add(address);
    public void Remove(Address address) => db.Addresses.Remove(address);
    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    private sealed class Transaction(IDbContextTransaction transaction) : IApplicationTransaction
    {
        public Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);
        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
