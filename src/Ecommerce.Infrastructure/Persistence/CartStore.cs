using System.Data;
using Ecommerce.Application.Carts;
using Ecommerce.Application.Common;
using Ecommerce.Domain.Carts;
using Ecommerce.Domain.Catalog;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ecommerce.Infrastructure.Persistence;

public sealed class CartStore(EcommerceDbContext db) : ICartStore
{
    public async Task<IApplicationTransaction> BeginSerializableAsync(CancellationToken ct) =>
        new Transaction(await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct));

    public Task<Cart?> FindByUserAsync(Guid userId, bool tracking, CancellationToken ct) =>
        (tracking ? db.Carts : db.Carts.AsNoTracking())
            .Include(c => c.Items).ThenInclude(i => i.Offer).ThenInclude(o => o.Company)
            .Include(c => c.Items).ThenInclude(i => i.Offer).ThenInclude(o => o.ProductVariant)
                .ThenInclude(v => v.Product).ThenInclude(p => p.Category)
            .Include(c => c.Items).ThenInclude(i => i.Offer).ThenInclude(o => o.ProductVariant)
                .ThenInclude(v => v.Product).ThenInclude(p => p.Brand)
            .Include(c => c.Items).ThenInclude(i => i.Offer).ThenInclude(o => o.ProductVariant)
                .ThenInclude(v => v.AttributeValues).ThenInclude(a => a.AttributeValue)
                .ThenInclude(a => a.AttributeDefinition)
            .AsSplitQuery()
            .SingleOrDefaultAsync(c => c.UserId == userId, ct);

    public Task<CompanyVariantOffer?> FindOfferAsync(int companyId, Guid variantId, CancellationToken ct) =>
        db.CompanyVariantOffers.AsNoTracking()
            .Include(o => o.Company)
            .Include(o => o.ProductVariant).ThenInclude(v => v.Product).ThenInclude(p => p.Category)
            .Include(o => o.ProductVariant).ThenInclude(v => v.Product).ThenInclude(p => p.Brand)
            .SingleOrDefaultAsync(o => o.CompanyId == companyId && o.ProductVariantId == variantId, ct);

    public void AddCart(Cart cart) => db.Carts.Add(cart);
    public void AddItem(CartItem item) => db.CartItems.Add(item);
    public void RemoveItem(CartItem item) => db.CartItems.Remove(item);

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
