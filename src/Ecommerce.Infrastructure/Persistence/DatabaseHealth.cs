using Ecommerce.Application.System;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Infrastructure.Persistence;

public sealed class DatabaseHealth(EcommerceDbContext db) : IDatabaseHealth
{
    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) =>
        db.Database.CanConnectAsync(cancellationToken);
    public string? ProviderName => db.Database.ProviderName;
}
