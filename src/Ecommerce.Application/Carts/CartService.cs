using Ecommerce.Application.Catalog;
using Ecommerce.Application.Common;
using Ecommerce.Domain.Carts;
using Ecommerce.Domain.Catalog;

namespace Ecommerce.Application.Carts;

/// <summary>
/// Customer cart (Notion section 7) extended with Company offers: a line is one Variant from one Company.
/// Prices are not stored on the cart; they always come from the live offer.
/// </summary>
public sealed class CartService(ICartStore store, TimeProvider clock)
{
    public async Task<CartView> GetAsync(Guid userId, CancellationToken ct) =>
        View(await store.FindByUserAsync(userId, false, ct), clock.GetUtcNow().UtcDateTime);

    public async Task<Outcome<CartView>> AddItemAsync(Guid userId, AddCartItemInput input, CancellationToken ct)
    {
        if (input.Quantity <= 0)
            return Outcome<CartView>.Fail(FailureKind.Invalid, "invalid_quantity", "CartQuantityInvalid");

        await using (var tx = await store.BeginSerializableAsync(ct))
        {
            var offer = await store.FindOfferAsync(input.CompanyId, input.ProductVariantId, ct);
            if (offer is null || !IsPurchasable(offer))
                return Outcome<CartView>.Fail(FailureKind.Invalid, "offer_unavailable", "CartOfferUnavailable");

            var cart = await store.FindByUserAsync(userId, true, ct);
            if (cart is null)
            {
                cart = new Cart { UserId = userId };
                store.AddCart(cart);
            }

            // Re-adding the same Variant from the same Company updates quantity instead of duplicating the line.
            var item = cart.Items.FirstOrDefault(x =>
                x.ProductVariantId == input.ProductVariantId && x.CompanyId == input.CompanyId);
            var quantity = (long)(item?.Quantity ?? 0) + input.Quantity;
            if (quantity > offer.StockQuantity)
                return Outcome<CartView>.Fail(FailureKind.Conflict, "insufficient_stock", "CartInsufficientStock");

            if (item is null)
                store.AddItem(new CartItem
                {
                    CartId = cart.Id,
                    ProductVariantId = input.ProductVariantId,
                    CompanyId = input.CompanyId,
                    Quantity = (int)quantity
                });
            else
                item.Quantity = (int)quantity;

            try { await store.SaveAsync(ct); }
            catch (DuplicateValueException)
            { return Outcome<CartView>.Fail(FailureKind.Conflict, "cart_conflict", "CartConflict"); }
            await tx.CommitAsync(ct);
        }
        return Outcome<CartView>.Success(await GetAsync(userId, ct));
    }

    public async Task<Outcome<CartView>> UpdateQuantityAsync(Guid userId, Guid itemId, int quantity, CancellationToken ct)
    {
        if (quantity <= 0)
            return Outcome<CartView>.Fail(FailureKind.Invalid, "invalid_quantity", "CartQuantityInvalid");

        await using (var tx = await store.BeginSerializableAsync(ct))
        {
            var cart = await store.FindByUserAsync(userId, true, ct);
            var item = cart?.Items.FirstOrDefault(x => x.Id == itemId);
            if (item is null)
                return Outcome<CartView>.Fail(FailureKind.NotFound, "cart_item_not_found", "CartItemNotFound");
            if (!IsPurchasable(item.Offer))
                return Outcome<CartView>.Fail(FailureKind.Invalid, "offer_unavailable", "CartOfferUnavailable");
            if (quantity > item.Offer.StockQuantity)
                return Outcome<CartView>.Fail(FailureKind.Conflict, "insufficient_stock", "CartInsufficientStock");

            item.Quantity = quantity;
            await store.SaveAsync(ct);
            await tx.CommitAsync(ct);
        }
        return Outcome<CartView>.Success(await GetAsync(userId, ct));
    }

    public async Task<Outcome<bool>> RemoveItemAsync(Guid userId, Guid itemId, CancellationToken ct)
    {
        var cart = await store.FindByUserAsync(userId, true, ct);
        var item = cart?.Items.FirstOrDefault(x => x.Id == itemId);
        if (item is null)
            return Outcome<bool>.Fail(FailureKind.NotFound, "cart_item_not_found", "CartItemNotFound");
        store.RemoveItem(item);
        await store.SaveAsync(ct);
        return Outcome<bool>.Success(true);
    }

    public async Task ClearAsync(Guid userId, CancellationToken ct)
    {
        var cart = await store.FindByUserAsync(userId, true, ct);
        if (cart is null || cart.Items.Count == 0) return;
        foreach (var item in cart.Items.ToArray()) store.RemoveItem(item);
        await store.SaveAsync(ct);
    }

    /// <summary>Same visibility rules as the public storefront.</summary>
    public static bool IsPurchasable(CompanyVariantOffer offer) =>
        offer.IsActive && offer.Company.IsActive &&
        offer.ProductVariant.IsActive && offer.ProductVariant.Product.IsActive &&
        offer.ProductVariant.Product.IsPublished &&
        offer.ProductVariant.Product.Category.IsActive &&
        (offer.ProductVariant.Product.Brand is null || offer.ProductVariant.Product.Brand.IsActive);

    private static CartView View(Cart? cart, DateTime now)
    {
        if (cart is null) return new(null, [], 0, 0, false);
        var items = cart.Items.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).Select(x => ItemView(x, now)).ToArray();
        return new(cart.Id, items, items.Sum(x => x.Quantity),
            items.Where(x => x.IsAvailable).Sum(x => x.LineTotal),
            items.Length > 0 && items.All(x => x.IsAvailable && x.HasEnoughStock));
    }

    private static CartItemView ItemView(CartItem item, DateTime now)
    {
        var offer = item.Offer;
        var unitPrice = offer.EffectivePrice(now);
        var variant = offer.ProductVariant;
        return new(item.Id, variant.ProductId, variant.Product.Name, variant.Product.Slug,
            variant.Id, variant.Sku,
            variant.AttributeValues.OrderBy(a => a.AttributeValue.AttributeDefinition.Name)
                .Select(a => new VariantOptionView(a.AttributeValue.AttributeDefinitionId,
                    a.AttributeValue.AttributeDefinition.Name, a.AttributeValueId, a.AttributeValue.Value))
                .ToArray(),
            offer.CompanyId, offer.Company.Name, unitPrice, item.Quantity, unitPrice * item.Quantity,
            offer.StockQuantity, IsPurchasable(offer), item.Quantity <= offer.StockQuantity,
            offer.HasActiveDiscount(now) ? offer.Price : null, offer.DiscountPercent(now));
    }
}
