using Ecommerce.Domain.Carts;

namespace Ecommerce.Domain.Catalog;

public sealed class CompanyVariantOffer
{
    public int CompanyId { get; set; }
    public Guid ProductVariantId { get; set; }

    /// <summary>The Company's base selling price.</summary>
    public decimal Price { get; set; }

    /// <summary>Optional discounted price set by the Company; always lower than <see cref="Price"/>.</summary>
    public decimal? DiscountPrice { get; set; }

    /// <summary>Optional UTC start of the discount; null means it applies immediately.</summary>
    public DateTime? DiscountStartsAt { get; set; }

    /// <summary>Optional UTC end (exclusive) of the discount; null means until the Company removes it.</summary>
    public DateTime? DiscountEndsAt { get; set; }

    public int StockQuantity { get; set; }

    /// <summary>
    /// UTC time the stock last reached zero; null while stock is above zero. The storefront keeps an out-of-stock
    /// product visible as unavailable for a set period after this time, then hides it.
    /// </summary>
    public DateTime? OutOfStockSince { get; set; }

    public bool IsActive { get; set; } = true;
    public Company Company { get; set; } = null!;
    public ProductVariant ProductVariant { get; set; } = null!;
    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

    /// <summary>Sets the stock and keeps <see cref="OutOfStockSince"/> in step: set when it reaches zero, cleared above zero.</summary>
    public void SetStock(int quantity, DateTime utcNow)
    {
        if (quantity > 0) OutOfStockSince = null;
        else if (StockQuantity > 0 || OutOfStockSince is null) OutOfStockSince = utcNow;
        StockQuantity = quantity;
    }

    public bool HasActiveDiscount(DateTime utcNow) =>
        DiscountPrice is { } discount && discount > 0 && discount < Price &&
        (DiscountStartsAt is null || DiscountStartsAt <= utcNow) &&
        (DiscountEndsAt is null || utcNow < DiscountEndsAt);

    /// <summary>The price the Customer pays now.</summary>
    public decimal EffectivePrice(DateTime utcNow) =>
        HasActiveDiscount(utcNow) ? DiscountPrice!.Value : Price;

    /// <summary>Whole-number discount percentage calculated from the two prices, or null without an active discount.</summary>
    public int? DiscountPercent(DateTime utcNow) =>
        HasActiveDiscount(utcNow) ? CalculateDiscountPercent(Price, DiscountPrice!.Value) : null;

    /// <summary>Rounded to the nearest whole percent (half away from zero), never shown as 0%.</summary>
    public static int CalculateDiscountPercent(decimal price, decimal discountPrice) =>
        Math.Max(1, (int)Math.Round((price - discountPrice) / price * 100, 0, MidpointRounding.AwayFromZero));
}
