using Ecommerce.Application.Security;
using Ecommerce.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Infrastructure.Persistence;

public sealed class RateLimitSettingsStore(EcommerceDbContext db) : IRateLimitSettingsStore
{
    public Task<RateLimitSettings> GetAsync(bool tracking, CancellationToken ct) =>
        (tracking ? db.RateLimitSettings : db.RateLimitSettings.AsNoTracking())
            .SingleAsync(x => x.Id == RateLimitSettings.SingletonId, ct);

    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
