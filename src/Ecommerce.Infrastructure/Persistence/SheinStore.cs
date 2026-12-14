using System.Data;
using Ecommerce.Application.Common;
using Ecommerce.Application.SheinRequests;
using Ecommerce.Domain.Customers;
using Ecommerce.Domain.SheinRequests;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ecommerce.Infrastructure.Persistence;

public sealed class SheinStore(EcommerceDbContext db) : ISheinStore
{
    public async Task<IApplicationTransaction> BeginSerializableAsync(CancellationToken ct) =>
        new Transaction(await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct));

    public async Task<IReadOnlyList<SheinCountry>> ListCountriesAsync(bool activeOnly, CancellationToken ct) =>
        await db.SheinCountries.AsNoTracking().Where(x => !activeOnly || x.IsActive)
            .OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync(ct);

    public Task<SheinCountry?> FindCountryAsync(int id, bool tracking, CancellationToken ct) =>
        (tracking ? db.SheinCountries : db.SheinCountries.AsNoTracking()).SingleOrDefaultAsync(x => x.Id == id, ct);

    public void AddCountry(SheinCountry country) => db.SheinCountries.Add(country);

    private IQueryable<SheinRequest> Requests(bool tracking) =>
        // Batch.Requests is loaded to split the batch shipping per item; that include points back to the
        // request, so read-only queries need identity resolution (plain no-tracking rejects the cycle).
        (tracking ? db.SheinRequests : db.SheinRequests.AsNoTrackingWithIdentityResolution())
            .Include(x => x.Country).Include(x => x.Images)
            .Include(x => x.Batch).ThenInclude(b => b!.Requests)
            .AsSplitQuery();

    public Task<SheinRequest?> FindRequestAsync(int id, Guid? customerId, bool tracking, CancellationToken ct) =>
        Requests(tracking).SingleOrDefaultAsync(x => x.Id == id && (customerId == null || x.CustomerId == customerId), ct);

    public async Task<IReadOnlyList<SheinRequest>> ListRequestsAsync(Guid? customerId, SheinRequestFilter f, int skip, int take, CancellationToken ct)
    {
        // Not Requests(): a list needs only each batch's item total, read by BatchItemCountsAsync.
        var query = db.SheinRequests.AsNoTracking().Include(x => x.Country).Include(x => x.Images)
            .Include(x => x.Batch).AsSplitQuery().AsQueryable();
        if (customerId is { } c) query = query.Where(x => x.CustomerId == c);
        if (f.Status is { } s) query = query.Where(x => x.Status == s);
        if (f.BatchId is { } b) query = query.Where(x => x.BatchId == b);
        if (f.From is { } from) query = query.Where(x => x.CreatedAt >= from);
        if (f.To is { } to) query = query.Where(x => x.CreatedAt < to);
        return await query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Skip(skip).Take(take).ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<int, int>> BatchItemCountsAsync(IReadOnlyCollection<int> batchIds,
        CancellationToken ct) =>
        batchIds.Count == 0
            ? new Dictionary<int, int>()
            : await db.SheinRequests.AsNoTracking().Where(x => x.BatchId != null && batchIds.Contains(x.BatchId.Value))
                .GroupBy(x => x.BatchId!.Value).Select(g => new { g.Key, Items = g.Sum(x => x.Quantity) })
                .ToDictionaryAsync(x => x.Key, x => x.Items, ct);

    public async Task<IReadOnlyList<SheinRequest>> FindRequestsAsync(IReadOnlyCollection<int> ids, CancellationToken ct) =>
        await db.SheinRequests.Include(x => x.Country).Include(x => x.Images)
            .Where(x => ids.Contains(x.Id)).AsSplitQuery().ToListAsync(ct);

    public void AddRequest(SheinRequest request) => db.SheinRequests.Add(request);

    public Task<SheinBatch?> FindBatchAsync(int id, bool tracking, CancellationToken ct) =>
        (tracking ? db.SheinBatches : db.SheinBatches.AsNoTracking())
            .Include(x => x.Country)
            .Include(x => x.Requests).ThenInclude(r => r.Country)
            .Include(x => x.Requests).ThenInclude(r => r.Images)
            .AsSplitQuery()
            .SingleOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<SheinBatch>> ListBatchesAsync(int skip, int take, CancellationToken ct) =>
        await db.SheinBatches.AsNoTracking().Include(x => x.Country).Include(x => x.Requests)
            .OrderByDescending(x => x.OrderedAt).ThenByDescending(x => x.Id)
            .Skip(skip).Take(take).AsSplitQuery().ToListAsync(ct);

    public void AddBatch(SheinBatch batch) => db.SheinBatches.Add(batch);

    public Task<Address?> FindAddressAsync(Guid customerId, Guid addressId, CancellationToken ct) =>
        db.Addresses.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == customerId && x.Id == addressId, ct);

    public async Task<IReadOnlyDictionary<Guid, string?>> CustomerEmailsAsync(IReadOnlyCollection<Guid> customerIds, CancellationToken ct) =>
        customerIds.Count == 0
            ? new Dictionary<Guid, string?>()
            : await db.Users.AsNoTracking().Where(u => customerIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.Email, ct);

    public async Task SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
        { throw new DuplicateValueException(); }
    }

    private sealed class Transaction(IDbContextTransaction transaction) : IApplicationTransaction
    {
        public Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);
        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
