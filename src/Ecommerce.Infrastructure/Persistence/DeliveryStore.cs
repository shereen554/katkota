using Ecommerce.Application.Common;
using Ecommerce.Application.Delivery;
using Ecommerce.Domain.Delivery;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Infrastructure.Persistence;

public sealed class DeliveryStore(EcommerceDbContext db) : IDeliveryStore
{
    public async Task<IReadOnlyList<DeliveryZone>> ListZonesAsync(bool activeOnly, CancellationToken ct) =>
        await db.DeliveryZones.AsNoTracking().Where(z => !activeOnly || z.IsActive)
            .OrderBy(z => z.Name).ThenBy(z => z.Id).ToListAsync(ct);

    public Task<DeliveryZone?> FindZoneAsync(int id, bool tracking, CancellationToken ct) =>
        (tracking ? db.DeliveryZones : db.DeliveryZones.AsNoTracking()).SingleOrDefaultAsync(z => z.Id == id, ct);

    public void AddZone(DeliveryZone zone) => db.DeliveryZones.Add(zone);
    public void RemoveZone(DeliveryZone zone) => db.DeliveryZones.Remove(zone);

    public Task<DeliverySettings> GetSettingsAsync(bool tracking, CancellationToken ct) =>
        (tracking ? db.DeliverySettings : db.DeliverySettings.AsNoTracking())
            .SingleAsync(s => s.Id == DeliverySettings.SingletonId, ct);

    public async Task SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
        { throw new DuplicateValueException(); }
    }
}
