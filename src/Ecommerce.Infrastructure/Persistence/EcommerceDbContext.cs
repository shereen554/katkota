using System.Linq.Expressions;
using Ecommerce.Domain.Carts;
using Ecommerce.Domain.Catalog;
using Ecommerce.Domain.Common;
using Ecommerce.Domain.Customers;
using Ecommerce.Domain.Orders;
using Ecommerce.Domain.SheinRequests;
using Ecommerce.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Infrastructure.Persistence;

public class EcommerceDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public EcommerceDbContext(DbContextOptions<EcommerceDbContext> options)
        : base(options)
    {
    }

    public DbSet<Address> Addresses => Set<Address>();

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<CompanyBrand> CompanyBrands => Set<CompanyBrand>();
    public DbSet<CompanyUser> CompanyUsers => Set<CompanyUser>();
    public DbSet<CompanyVariantOffer> CompanyVariantOffers => Set<CompanyVariantOffer>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<AttributeDefinition> AttributeDefinitions => Set<AttributeDefinition>();
    public DbSet<AttributeValue> AttributeValues => Set<AttributeValue>();
    public DbSet<VariantAttributeValue> VariantAttributeValues => Set<VariantAttributeValue>();

    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderAddress> OrderAddresses => Set<OrderAddress>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();

    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Ecommerce.Domain.Security.RateLimitSettings> RateLimitSettings => Set<Ecommerce.Domain.Security.RateLimitSettings>();
    public DbSet<Ecommerce.Domain.Chat.Conversation> Conversations => Set<Ecommerce.Domain.Chat.Conversation>();
    public DbSet<Ecommerce.Domain.Chat.ChatMessage> ChatMessages => Set<Ecommerce.Domain.Chat.ChatMessage>();

    public DbSet<Ecommerce.Domain.Delivery.DeliveryZone> DeliveryZones => Set<Ecommerce.Domain.Delivery.DeliveryZone>();
    public DbSet<Ecommerce.Domain.Delivery.DeliverySettings> DeliverySettings => Set<Ecommerce.Domain.Delivery.DeliverySettings>();

    public DbSet<SheinCountry> SheinCountries => Set<SheinCountry>();
    public DbSet<SheinRequest> SheinRequests => Set<SheinRequest>();
    public DbSet<SheinRequestImage> SheinRequestImages => Set<SheinRequestImage>();
    public DbSet<SheinBatch> SheinBatches => Set<SheinBatch>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(EcommerceDbContext).Assembly);
        // Order numbers ORD-000001, ORD-000002, ... (never reused, even if a checkout is rolled back).
        builder.HasSequence<long>("OrderNumbers").StartsAt(1).IncrementsBy(1);
        ApplySoftDeleteQueryFilters(builder);
        builder.Entity<CompanyBrand>().HasQueryFilter(x => !x.Company.IsDeleted && !x.Brand.IsDeleted);
        builder.Entity<CompanyUser>().HasQueryFilter(x => !x.Company.IsDeleted);
        builder.Entity<CompanyVariantOffer>().HasQueryFilter(x => !x.Company.IsDeleted && !x.ProductVariant.IsDeleted);

        // Optimistic concurrency (SQL Server rowversion): a save fails when another request changed the same row
        // after it was read, instead of silently overwriting it (e.g. confirm vs cancel, deposit vs cancel).
        foreach (var type in new[] { typeof(Order), typeof(OrderItem), typeof(Shipment), typeof(Ecommerce.Domain.SheinRequests.SheinRequest) })
            builder.Entity(type).Property<byte[]>("RowVersion").IsRowVersion();
    }

    public override int SaveChanges()
    {
        ApplyAuditFields();
        return base.SaveChanges();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditFields();
        try { return await base.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { throw new Ecommerce.Application.Common.ConcurrencyConflictException(); }
    }

    private void ApplyAuditFields()
    {
        var utcNow = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<AuditedEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = utcNow;
                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAt = utcNow;
                    break;

                // Carts are working data, not history: removed lines and carts are deleted for real.
                // Orders keep their own snapshot, so nothing in order history depends on cart rows.
                case EntityState.Deleted when entry.Entity is Cart or CartItem:
                    break;

                case EntityState.Deleted:
                    entry.State = EntityState.Modified;
                    entry.Entity.IsDeleted = true;
                    entry.Entity.UpdatedAt = utcNow;
                    break;
            }
        }
    }

    private static void ApplySoftDeleteQueryFilters(ModelBuilder builder)
    {
        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            if (!typeof(AuditedEntity).IsAssignableFrom(entityType.ClrType))
                continue;

            var parameter = Expression.Parameter(entityType.ClrType, "entity");
            var property = Expression.Property(parameter, nameof(AuditedEntity.IsDeleted));
            var compare = Expression.Equal(property, Expression.Constant(false));
            var lambda = Expression.Lambda(compare, parameter);

            builder.Entity(entityType.ClrType).HasQueryFilter(lambda);
        }
    }
}
