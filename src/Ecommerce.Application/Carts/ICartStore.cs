using Ecommerce.Application.Common;
using Ecommerce.Domain.Carts;
using Ecommerce.Domain.Catalog;

namespace Ecommerce.Application.Carts;

public interface ICartStore
{
    Task<IApplicationTransaction> BeginSerializableAsync(CancellationToken ct);

    /// <summary>The user cart with items, offers, Companies, Variants, Products, Categories, Brands and options.</summary>
    Task<Cart?> FindByUserAsync(Guid userId, bool tracking, CancellationToken ct);

    /// <summary>The offer with Company, Variant, Product, Category and Brand loaded.</summary>
    Task<CompanyVariantOffer?> FindOfferAsync(int companyId, Guid variantId, CancellationToken ct);

    void AddCart(Cart cart);
    void AddItem(CartItem item);
    void RemoveItem(CartItem item);
    Task SaveAsync(CancellationToken ct);
}
