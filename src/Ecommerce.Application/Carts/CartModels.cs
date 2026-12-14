using Ecommerce.Application.Catalog;

namespace Ecommerce.Application.Carts;

public sealed record AddCartItemInput(Guid ProductVariantId, int CompanyId, int Quantity);

/// <summary>
/// One cart line priced from the live Company offer. IsAvailable is false when the offer,
/// Company, Variant, Product, Category or Brand is no longer active; such lines are excluded from Subtotal.
/// UnitPrice includes an active Company discount; OriginalUnitPrice and DiscountPercent are set only then.
/// </summary>
public sealed record CartItemView(Guid Id, int ProductId, string ProductName, string ProductSlug,
    Guid ProductVariantId, string Sku, IReadOnlyList<VariantOptionView> Options,
    int CompanyId, string CompanyName, decimal UnitPrice, int Quantity, decimal LineTotal,
    int AvailableStock, bool IsAvailable, bool HasEnoughStock, decimal? OriginalUnitPrice, int? DiscountPercent);

public sealed record CartView(Guid? Id, IReadOnlyList<CartItemView> Items, int TotalQuantity,
    decimal Subtotal, bool CanCheckout);
