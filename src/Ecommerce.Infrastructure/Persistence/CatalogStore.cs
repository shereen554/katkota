using System.Data;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Common;
using Ecommerce.Domain.Catalog;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ecommerce.Infrastructure.Persistence;

public sealed class CatalogStore(EcommerceDbContext db) : ICatalogStore
{
    public async Task<IApplicationTransaction> BeginSerializableAsync(CancellationToken ct) =>
        new Transaction(await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct));

    public async Task SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new DuplicateValueException();
        }
    }

    public void Add<T>(T entity) where T : class => db.Set<T>().Add(entity);
    public void Remove<T>(T entity) where T : class => db.Set<T>().Remove(entity);

    public async Task<IReadOnlyList<Company>> ListCompaniesAsync(CancellationToken ct) =>
        await db.Companies.AsNoTracking().OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync(ct);
    public Task<Company?> FindCompanyAsync(int id, bool tracking, CancellationToken ct) =>
        (tracking ? db.Companies : db.Companies.AsNoTracking()).SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> CompanyNameExistsAsync(string name, int exceptId, CancellationToken ct) =>
        db.Companies.AnyAsync(x => x.Id != exceptId && x.Name == name, ct);
    public Task<bool> CompanyHasBrandsAsync(int id, CancellationToken ct) =>
        CompanyInUseAsync(id, ct);
    private async Task<bool> CompanyInUseAsync(int id, CancellationToken ct) =>
        await db.CompanyBrands.AnyAsync(x => x.CompanyId == id, ct) ||
        await db.CompanyUsers.AnyAsync(x => x.CompanyId == id, ct) ||
        await db.CompanyVariantOffers.AnyAsync(x => x.CompanyId == id, ct);
    public Task<bool> CompanyBrandExistsAsync(int companyId, int brandId, CancellationToken ct) =>
        db.CompanyBrands.AnyAsync(x => x.CompanyId == companyId && x.BrandId == brandId, ct);
    public Task<bool> CompanyBrandHasOffersAsync(int companyId, int brandId, CancellationToken ct) =>
        db.CompanyVariantOffers.AnyAsync(x => x.CompanyId == companyId && x.ProductVariant.Product.BrandId == brandId, ct);

    public async Task<IReadOnlyList<Brand>> ListBrandsAsync(int? companyId, CancellationToken ct) =>
        await db.Brands.AsNoTracking().Include(x => x.CompanyBrands)
            .Where(x => !companyId.HasValue || x.CompanyBrands.Any(link => link.CompanyId == companyId.Value))
            .OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync(ct);
    public Task<Brand?> FindBrandAsync(int id, bool tracking, CancellationToken ct) =>
        (tracking ? db.Brands : db.Brands.AsNoTracking()).Include(x => x.CompanyBrands).SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<Brand?> FindBrandByNameAsync(string name, bool tracking, CancellationToken ct) =>
        (tracking ? db.Brands : db.Brands.AsNoTracking()).Include(x => x.CompanyBrands)
            .SingleOrDefaultAsync(x => x.NormalizedName == name.Trim().ToUpper(), ct);
    public Task<bool> BrandNameExistsAsync(string name, int exceptId, CancellationToken ct) =>
        db.Brands.AnyAsync(x => x.Id != exceptId && x.NormalizedName == name.Trim().ToUpper(), ct);
    public Task<bool> BrandHasCompaniesAsync(int id, CancellationToken ct) =>
        db.CompanyBrands.AnyAsync(x => x.BrandId == id, ct);
    public Task<bool> BrandHasProductsAsync(int id, CancellationToken ct) =>
        db.Products.AnyAsync(x => x.BrandId == id, ct);

    public async Task<IReadOnlyList<Category>> ListCategoriesAsync(string? search, CancellationToken ct)
    {
        var query = db.Categories.AsNoTracking();
        if (search is not null)
            foreach (var pattern in SearchNormalization.WordPatterns(search))
                query = query.Where(x => EF.Functions.Like(x.SearchName, pattern, "\\"));
        return await query.OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync(ct);
    }
    public Task<Category?> FindCategoryAsync(int id, bool tracking, CancellationToken ct) =>
        (tracking ? db.Categories : db.Categories.AsNoTracking()).SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> CategorySlugExistsAsync(string slug, int exceptId, CancellationToken ct) =>
        db.Categories.AnyAsync(x => x.Id != exceptId && x.Slug == slug, ct);
    public async Task<bool> CategoryHasChildrenOrProductsAsync(int id, CancellationToken ct) =>
        await db.Categories.AnyAsync(x => x.ParentCategoryId == id, ct) ||
        await db.Products.AnyAsync(x => x.CategoryId == id, ct);

    public async Task<(int Total, IReadOnlyList<Product> Items)> ListProductsAsync(int? categoryId, string? search,
        int skip, int take, CancellationToken ct)
    {
        var query = db.Products.AsNoTracking().Where(x => !categoryId.HasValue || x.CategoryId == categoryId.Value);
        if (search is not null)
            foreach (var pattern in SearchNormalization.WordPatterns(search))
                query = query.Where(x => EF.Functions.Like(x.SearchName, pattern, "\\"));
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.Name).ThenBy(x => x.Id).Skip(skip).Take(take).ToListAsync(ct);
        return (total, items);
    }
    public Task<Product?> FindProductAsync(int id, bool tracking, CancellationToken ct) =>
        (tracking ? db.Products : db.Products.AsNoTracking()).SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> ProductSlugExistsAsync(string slug, int exceptId, CancellationToken ct) =>
        db.Products.AnyAsync(x => x.Id != exceptId && x.Slug == slug, ct);
    public async Task<bool> ProductHasVariantsOrImagesAsync(int id, CancellationToken ct) =>
        await db.ProductVariants.AnyAsync(x => x.ProductId == id, ct) ||
        await db.ProductImages.AnyAsync(x => x.ProductId == id, ct);
    public Task<bool> ProductHasOffersAsync(int id, CancellationToken ct) =>
        db.CompanyVariantOffers.AnyAsync(x => x.ProductVariant.ProductId == id, ct);

    public Task<Product?> FindProductWithRelationsAsync(int id, CancellationToken ct) =>
        db.Products.Include(x => x.Category).Include(x => x.Brand).SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> ProductHasActiveVariantAsync(int id, CancellationToken ct) =>
        db.ProductVariants.AnyAsync(x => x.ProductId == id && x.IsActive, ct);

    public async Task<IReadOnlyList<ProductImage>> ListProductImagesAsync(int productId, bool tracking, CancellationToken ct) =>
        await (tracking ? db.ProductImages : db.ProductImages.AsNoTracking())
            .Where(x => x.ProductId == productId)
            .OrderByDescending(x => x.IsMain).ThenBy(x => x.SortOrder).ThenBy(x => x.CreatedAt).ToListAsync(ct);
    public Task<bool> VariantBelongsToProductAsync(Guid variantId, int productId, CancellationToken ct) =>
        db.ProductVariants.AnyAsync(x => x.Id == variantId && x.ProductId == productId, ct);

    private sealed class Transaction(IDbContextTransaction transaction) : IApplicationTransaction
    {
        public Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);
        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
