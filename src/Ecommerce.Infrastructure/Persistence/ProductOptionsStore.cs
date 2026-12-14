using System.Data;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Common;
using Ecommerce.Domain.Catalog;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ecommerce.Infrastructure.Persistence;

public sealed class ProductOptionsStore(EcommerceDbContext db) : IProductOptionsStore
{
    public async Task<IApplicationTransaction> BeginSerializableAsync(CancellationToken ct) =>
        new Transaction(await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct));

    public async Task SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
        { throw new DuplicateValueException(); }
    }

    public void Add<T>(T entity) where T : class => db.Set<T>().Add(entity);
    public void Remove<T>(T entity) where T : class => db.Set<T>().Remove(entity);
    public void RemoveLinks(IEnumerable<VariantAttributeValue> links) => db.Set<VariantAttributeValue>().RemoveRange(links);

    public async Task<IReadOnlyList<AttributeDefinition>> ListAttributesAsync(CancellationToken ct) =>
        await db.AttributeDefinitions.AsNoTracking().OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync(ct);
    public Task<AttributeDefinition?> FindAttributeAsync(Guid id, bool tracking, CancellationToken ct) =>
        (tracking ? db.AttributeDefinitions : db.AttributeDefinitions.AsNoTracking()).SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> AttributeNameExistsAsync(string name, Guid exceptId, CancellationToken ct) =>
        db.AttributeDefinitions.AnyAsync(x => x.Id != exceptId && x.Name == name, ct);
    public Task<bool> AttributeHasValuesAsync(Guid id, CancellationToken ct) =>
        db.AttributeValues.AnyAsync(x => x.AttributeDefinitionId == id, ct);
    public async Task<IReadOnlyList<AttributeValue>> ListValuesAsync(Guid attributeId, CancellationToken ct) =>
        await db.AttributeValues.AsNoTracking().Where(x => x.AttributeDefinitionId == attributeId)
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Value).ThenBy(x => x.Id).ToListAsync(ct);
    public Task<AttributeValue?> FindValueAsync(Guid id, bool tracking, CancellationToken ct) =>
        (tracking ? db.AttributeValues : db.AttributeValues.AsNoTracking()).SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> ValueExistsAsync(Guid attributeId, string value, Guid exceptId, CancellationToken ct) =>
        db.AttributeValues.AnyAsync(x => x.Id != exceptId && x.AttributeDefinitionId == attributeId && x.Value == value, ct);
    public Task<bool> ValueInUseAsync(Guid id, CancellationToken ct) =>
        db.Set<VariantAttributeValue>().AnyAsync(x => x.AttributeValueId == id, ct);
    public async Task<IReadOnlyList<AttributeValue>> FindValuesAsync(IReadOnlyList<Guid> ids, CancellationToken ct) =>
        await db.AttributeValues.AsNoTracking().Include(x => x.AttributeDefinition)
            .Where(x => ids.Contains(x.Id)).ToListAsync(ct);

    public Task<bool> ProductExistsAsync(int productId, CancellationToken ct) =>
        db.Products.AnyAsync(x => x.Id == productId, ct);
    private IQueryable<ProductVariant> WithOptions() => db.ProductVariants
        .Include(x => x.AttributeValues).ThenInclude(x => x.AttributeValue).ThenInclude(x => x.AttributeDefinition);
    public async Task<IReadOnlyList<ProductVariant>> ListVariantsAsync(int productId, CancellationToken ct) =>
        await WithOptions().AsNoTracking().AsSplitQuery().Where(x => x.ProductId == productId)
            .OrderBy(x => x.Sku).ThenBy(x => x.Id).ToListAsync(ct);
    public Task<ProductVariant?> FindVariantAsync(int productId, Guid variantId, bool tracking, CancellationToken ct) =>
        (tracking ? WithOptions() : WithOptions().AsNoTracking()).AsSplitQuery()
            .SingleOrDefaultAsync(x => x.ProductId == productId && x.Id == variantId, ct);
    public Task<bool> SkuExistsAsync(string sku, Guid exceptId, CancellationToken ct) =>
        db.ProductVariants.AnyAsync(x => x.Id != exceptId && x.Sku == sku, ct);
    public Task<bool> BarcodeExistsAsync(string barcode, Guid exceptId, CancellationToken ct) =>
        db.ProductVariants.AnyAsync(x => x.Id != exceptId && x.Barcode == barcode, ct);
    public async Task<bool> SelectionExistsAsync(int productId, Guid exceptId, IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        var selections = await db.ProductVariants.AsNoTracking()
            .Where(x => x.ProductId == productId && x.Id != exceptId)
            .Select(x => new { x.Id, ValueIds = x.AttributeValues.Select(y => y.AttributeValueId).ToList() })
            .ToListAsync(ct);
        var requested = ids.Order().ToArray();
        return selections.Any(x => x.ValueIds.Order().SequenceEqual(requested));
    }
    public async Task<bool> VariantInUseAsync(Guid variantId, CancellationToken ct) =>
        await db.CartItems.AnyAsync(x => x.ProductVariantId == variantId, ct) ||
        await db.OrderItems.AnyAsync(x => x.ProductVariantId == variantId, ct) ||
        await db.ProductImages.AnyAsync(x => x.ProductVariantId == variantId, ct) ||
        await db.CompanyVariantOffers.AnyAsync(x => x.ProductVariantId == variantId, ct);

    private sealed class Transaction(IDbContextTransaction transaction) : IApplicationTransaction
    {
        public Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);
        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
