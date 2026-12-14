using System.Data;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Common;
using Ecommerce.Domain.Catalog;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ecommerce.Infrastructure.Persistence;

public sealed class CompanyOffersStore(EcommerceDbContext db) : ICompanyOffersStore
{
    public async Task<IApplicationTransaction> BeginSerializableAsync(CancellationToken ct) =>
        new Transaction(await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct));
    public Task<bool> CompanyBrandMatchesVariantAsync(int companyId, int productId, Guid variantId, CancellationToken ct) =>
        db.ProductVariants.AnyAsync(x => x.Id == variantId && x.ProductId == productId &&
            (x.Product.BrandId == null ||
             db.CompanyBrands.Any(link => link.CompanyId == companyId && link.BrandId == x.Product.BrandId)), ct);
    public async Task<IReadOnlyList<CompanyVariantOffer>> ListAsync(int companyId, int productId, CancellationToken ct) =>
        await db.CompanyVariantOffers.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.ProductVariant.ProductId == productId)
            .OrderBy(x => x.ProductVariant.Sku).ToListAsync(ct);
    public async Task<IReadOnlyList<Product>> ListCatalogAsync(int companyId, string? search, int? brandId,
        IReadOnlyCollection<int>? categoryIds, bool? hasOffer, int skip, int take, CancellationToken ct)
    {
        var products = db.Products.AsNoTracking().Where(p => p.BrandId == null ||
            db.CompanyBrands.Any(link => link.CompanyId == companyId && link.BrandId == p.BrandId));
        if (search is not null)
            // Every word must match the name or one of the SKUs.
            foreach (var pattern in SearchNormalization.WordPatterns(search))
                products = products.Where(p => EF.Functions.Like(p.SearchName, pattern, "\\") ||
                    p.Variants.Any(v => EF.Functions.Like(v.Sku, pattern, "\\")));
        if (brandId is { } brand) products = products.Where(p => p.BrandId == brand);
        if (categoryIds is not null) products = products.Where(p => categoryIds.Contains(p.CategoryId));
        if (hasOffer == true)
            products = products.Where(p => p.Variants.Any(v => v.CompanyOffers.Any(o => o.CompanyId == companyId)));
        else if (hasOffer == false)
            products = products.Where(p => !p.Variants.Any(v => v.CompanyOffers.Any(o => o.CompanyId == companyId)));

        return await products.OrderBy(p => p.Name).ThenBy(p => p.Id).Skip(skip).Take(take)
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .Include(p => p.Variants)
                .ThenInclude(v => v.AttributeValues).ThenInclude(a => a.AttributeValue)
                .ThenInclude(a => a.AttributeDefinition)
            .Include(p => p.Variants)
                .ThenInclude(v => v.CompanyOffers.Where(o => o.CompanyId == companyId))
            .AsSplitQuery().ToListAsync(ct);
    }
    public Task<CompanyVariantOffer?> FindAsync(int companyId, int productId, Guid variantId, bool tracking, CancellationToken ct) =>
        (tracking ? db.CompanyVariantOffers : db.CompanyVariantOffers.AsNoTracking())
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.ProductVariantId == variantId &&
                x.ProductVariant.ProductId == productId, ct);
    public void Add(CompanyVariantOffer offer) => db.CompanyVariantOffers.Add(offer);
    public void Remove(CompanyVariantOffer offer) => db.CompanyVariantOffers.Remove(offer);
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
