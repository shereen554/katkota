using Ecommerce.Infrastructure.Data.Seeders;
using Ecommerce.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Infrastructure;

public static class InfrastructureInitializer
{
    /// <param name="migrateDatabase">Apply pending EF migrations first (hosted servers without a console).</param>
    public static async Task InitializeInfrastructureAsync(this IServiceProvider services, bool migrateDatabase = false)
    {
        using var scope = services.CreateScope();
        if (migrateDatabase)
            await scope.ServiceProvider.GetRequiredService<EcommerceDbContext>().Database.MigrateAsync();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        await RoleSeeder.SeedAsync(roles);
    }
}
