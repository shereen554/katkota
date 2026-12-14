using Ecommerce.Domain.Catalog;
using Ecommerce.Infrastructure.Identity;
using Ecommerce.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Infrastructure.Data.Seeders;

public static class DemoDataSeeder
{
    public static async Task SeedDemoAsync(this IServiceProvider services, string password)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EcommerceDbContext>();
        await db.Database.MigrateAsync();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await RoleSeeder.SeedAsync(roles);

        var admin = await EnsureUserAsync(users, "demo-admin@example.com", "Demo System Admin", "Admin", password);
        var northUser = await EnsureUserAsync(users, "demo-north@example.com", "Demo North Company", "Company", password);
        var southUser = await EnsureUserAsync(users, "demo-south@example.com", "Demo South Company", "Company", password);
        _ = await EnsureUserAsync(users, "demo-customer@example.com", "Demo Customer", "Customer", password);

        var north = await EnsureCompanyAsync(db, "Demo North Company");
        var south = await EnsureCompanyAsync(db, "Demo South Company");
        await EnsureCompanyUserAsync(db, north.Id, northUser.Id);
        await EnsureCompanyUserAsync(db, south.Id, southUser.Id);

        var brand = await db.Brands.SingleOrDefaultAsync(x => x.Name == "Demo Shared Brand");
        if (brand is null)
        {
            brand = new Brand { Name = "Demo Shared Brand" };
            db.Brands.Add(brand);
            await db.SaveChangesAsync();
        }
        await EnsureCompanyBrandAsync(db, north.Id, brand.Id);
        await EnsureCompanyBrandAsync(db, south.Id, brand.Id);

        var category = await db.Categories.SingleOrDefaultAsync(x => x.Slug == "demo-phones");
        if (category is null)
        {
            category = new Category { Name = "Demo Phones", SearchName = "demo phones", Slug = "demo-phones" };
            db.Categories.Add(category);
            await db.SaveChangesAsync();
        }
        var product = await db.Products.SingleOrDefaultAsync(x => x.Slug == "demo-phone");
        if (product is null)
        {
            product = new Product { Name = "Demo Phone", SearchName = "demo phone", Slug = "demo-phone",
                BrandId = brand.Id, CategoryId = category.Id, IsActive = true,
                IsPublished = true, PublishedAt = DateTime.UtcNow };
            db.Products.Add(product);
            await db.SaveChangesAsync();
        }
        var variant = await db.ProductVariants.SingleOrDefaultAsync(x => x.Sku == "DEMO-PHONE-128");
        if (variant is null)
        {
            variant = new ProductVariant { ProductId = product.Id, Sku = "DEMO-PHONE-128", IsActive = true };
            db.ProductVariants.Add(variant);
            await db.SaveChangesAsync();
        }
        await EnsureOfferAsync(db, north.Id, variant.Id, 100m, 10);
        await EnsureOfferAsync(db, south.Id, variant.Id, 120m, 6);
        var generic = await db.Products.SingleOrDefaultAsync(x => x.Slug == "demo-generic-charger");
        if (generic is null)
        {
            generic = new Product { Name = "Demo Generic Charger", SearchName = "demo generic charger",
                Slug = "demo-generic-charger", CategoryId = category.Id, BrandId = null, IsActive = true,
                IsPublished = true, PublishedAt = DateTime.UtcNow };
            db.Products.Add(generic);
            await db.SaveChangesAsync();
        }
        var genericVariant = await db.ProductVariants.SingleOrDefaultAsync(x => x.Sku == "DEMO-CHARGER-USB-C");
        if (genericVariant is null)
        {
            genericVariant = new ProductVariant { ProductId = generic.Id, Sku = "DEMO-CHARGER-USB-C", IsActive = true };
            db.ProductVariants.Add(genericVariant);
            await db.SaveChangesAsync();
        }
        await EnsureOfferAsync(db, north.Id, genericVariant.Id, 25m, 15);
        await EnsureOfferAsync(db, south.Id, genericVariant.Id, 28m, 7);
        _ = admin;
    }

    private static async Task<ApplicationUser> EnsureUserAsync(UserManager<ApplicationUser> users,
        string email, string name, string role, string password)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { Id = Guid.NewGuid(), FullName = name, Email = email, UserName = email };
            var result = await users.CreateAsync(user, password);
            if (!result.Succeeded) throw new InvalidOperationException(
                $"Could not create demo account {email}: {string.Join(", ", result.Errors.Select(x => x.Description))}");
        }
        if (!await users.IsInRoleAsync(user, role))
        {
            var result = await users.AddToRoleAsync(user, role);
            if (!result.Succeeded) throw new InvalidOperationException($"Could not assign demo role {role}.");
        }
        return user;
    }

    private static async Task<Company> EnsureCompanyAsync(EcommerceDbContext db, string name)
    {
        var company = await db.Companies.SingleOrDefaultAsync(x => x.Name == name);
        if (company is not null) return company;
        company = new Company { Name = name };
        db.Companies.Add(company);
        await db.SaveChangesAsync();
        return company;
    }

    private static async Task EnsureCompanyUserAsync(EcommerceDbContext db, int companyId, Guid userId)
    {
        if (await db.CompanyUsers.AnyAsync(x => x.CompanyId == companyId && x.UserId == userId)) return;
        db.CompanyUsers.Add(new CompanyUser { CompanyId = companyId, UserId = userId });
        await db.SaveChangesAsync();
    }

    private static async Task EnsureCompanyBrandAsync(EcommerceDbContext db, int companyId, int brandId)
    {
        if (await db.CompanyBrands.AnyAsync(x => x.CompanyId == companyId && x.BrandId == brandId)) return;
        db.CompanyBrands.Add(new CompanyBrand { CompanyId = companyId, BrandId = brandId });
        await db.SaveChangesAsync();
    }

    private static async Task EnsureOfferAsync(EcommerceDbContext db, int companyId, Guid variantId, decimal price, int stock)
    {
        if (await db.CompanyVariantOffers.AnyAsync(x => x.CompanyId == companyId && x.ProductVariantId == variantId)) return;
        db.CompanyVariantOffers.Add(new CompanyVariantOffer { CompanyId = companyId, ProductVariantId = variantId,
            Price = price, StockQuantity = stock });
        await db.SaveChangesAsync();
    }
}
