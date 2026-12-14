using Ecommerce.Infrastructure.Identity;
using Ecommerce.Application.Carts;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Customers;
using Ecommerce.Application.Identity;
using Ecommerce.Application.SheinRequests;
using Ecommerce.Application.Orders;
using Ecommerce.Infrastructure.Notifications;
using Ecommerce.Application.System;
using Ecommerce.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ecommerce.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' was not found.");

        services.AddDbContext<EcommerceDbContext>(options =>
            options.UseSqlServer(connectionString));
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ICatalogStore, CatalogStore>();
        services.AddScoped<IProductOptionsStore, ProductOptionsStore>();
        services.AddScoped<ICompanyOffersStore, CompanyOffersStore>();
        services.AddScoped<IStorefrontStore, StorefrontStore>();
        // Singletons: each keeps its in-memory copy of the catalog and rebuilds it in the background.
        services.AddSingleton<ICatalogSearchSource, CatalogSearchSource>();
        services.AddSingleton<StorefrontListingSource>();
        services.AddSingleton(provider =>
        {
            // Production: set Storage:UploadsPath to a folder outside the deploy folder so a redeploy keeps the files.
            var root = configuration["Storage:UploadsPath"] is { Length: > 0 } configured
                ? configured
                : Path.Combine(provider.GetRequiredService<Microsoft.Extensions.Hosting.IHostEnvironment>().ContentRootPath, "uploads");
            var publicBase = configuration["Storage:PublicBaseUrl"];
            return new Files.FileStorageOptions(Path.GetFullPath(root), Files.FileStorageOptions.DefaultRequestPath,
                string.IsNullOrWhiteSpace(publicBase) ? null : publicBase.Trim());
        });
        services.AddSingleton<Ecommerce.Application.Common.IFileStorage, Files.LocalFileStorage>();
        services.AddScoped<ICartStore, CartStore>();
        services.AddScoped<IAddressStore, AddressStore>();
        services.AddScoped<ISheinStore, SheinStore>();
        services.AddScoped<IOrderStore, OrderStore>();
        services.AddScoped<Ecommerce.Application.Security.IRateLimitSettingsStore, RateLimitSettingsStore>();
        services.AddScoped<Ecommerce.Application.Chat.IChatStore, ChatStore>();
        services.AddScoped<Ecommerce.Application.Delivery.IDeliveryStore, DeliveryStore>();
        services.AddScoped<INotificationStore, NotificationStore>();
        services.AddSingleton<IWhatsAppSender, LoggingWhatsAppSender>();
        services.AddScoped<IIdentityStore, IdentityStore>();
        services.AddScoped<IDatabaseHealth, DatabaseHealth>();

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;

                // Safety net against guessing from many devices. Per device, login throttling (Admin settings)
                // blocks sooner, so a stranger cannot lock a real user's account with a few wrong passwords.
                options.Lockout.MaxFailedAccessAttempts = 20;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddSignInManager()
            .AddEntityFrameworkStores<EcommerceDbContext>()
            // Email provider: 6-digit password reset codes. Default providers: the internal reset token.
            .AddDefaultTokenProviders();
        services.AddDataProtection();
        services.AddSingleton<IEmailSender>(provider => new LoggingEmailSender(
            provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<LoggingEmailSender>>(),
            configuration.GetValue("Email:LogMessageValues", false)));

        return services;
    }
}
