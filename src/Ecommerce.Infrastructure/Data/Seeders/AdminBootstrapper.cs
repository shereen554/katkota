using Ecommerce.Infrastructure.Identity;
using Ecommerce.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Infrastructure.Data.Seeders;

public static class AdminBootstrapper
{
    public static async Task BootstrapAdminAsync(this IServiceProvider services,
        string fullName, string email, string password)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EcommerceDbContext>();
        await db.Database.MigrateAsync();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        await RoleSeeder.SeedAsync(roles);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var normalizedEmail = email.Trim();
        var existing = await users.FindByEmailAsync(normalizedEmail);
        if (existing is not null)
        {
            if (await users.IsInRoleAsync(existing, "Admin")) return;
            throw new InvalidOperationException("Bootstrap email already belongs to a non-Admin account.");
        }
        if (fullName.Trim().Length > ApplicationUser.MaxFullNameLength)
            throw new InvalidOperationException(
                $"BootstrapAdmin:FullName must be at most {ApplicationUser.MaxFullNameLength} characters.");
        var user = new ApplicationUser { Id = Guid.NewGuid(), FullName = fullName.Trim(),
            Email = normalizedEmail, UserName = normalizedEmail };
        var created = await users.CreateAsync(user, password);
        if (!created.Succeeded)
            throw new InvalidOperationException("Could not create the initial Admin: " +
                string.Join(", ", created.Errors.Select(x => x.Description)));
        var assigned = await users.AddToRoleAsync(user, "Admin");
        if (!assigned.Succeeded)
        {
            await users.DeleteAsync(user);
            throw new InvalidOperationException("Could not assign the initial Admin role.");
        }
    }
}
