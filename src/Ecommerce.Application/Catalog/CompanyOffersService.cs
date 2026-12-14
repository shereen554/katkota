using Ecommerce.Application.Common;
using Ecommerce.Domain.Catalog;

namespace Ecommerce.Application.Catalog;

public sealed class CompanyOffersService(ICompanyOffersStore store, IStorefrontStore categories, TimeProvider clock)
{
    /// <summary>
    /// Products and variants the Company may offer, each variant with the Company's own offer or null.
    /// Lets a Company find productId/variantId before PUT .../offers/{variantId}.
    /// </summary>
    public async Task<IReadOnlyList<CompanyCatalogProductView>> ListCatalogAsync(int companyId,
        CompanyCatalogFilter filter, int page, int pageSize, CancellationToken ct)
    {
        IReadOnlyCollection<int>? categoryIds = null;
        if (filter.CategoryId is { } categoryId)
            categoryIds = StorefrontService.WithDescendants(categoryId, await categories.ListCategoryTreeAsync(ct));
        var search = string.IsNullOrWhiteSpace(filter.Search) ? null : ArabicSearch.Normalize(filter.Search);
        var now = clock.GetUtcNow().UtcDateTime;
        var products = await store.ListCatalogAsync(companyId, search, filter.BrandId, categoryIds,
            filter.HasOffer, (page - 1) * pageSize, pageSize, ct);
        return products.Select(p => new CompanyCatalogProductView(p.Id, p.Name, p.Slug, p.CategoryId,
            p.Category.Name, p.BrandId, p.Brand?.Name, p.IsActive,
            p.Variants.OrderBy(v => v.Sku).Select(v => new CompanyCatalogVariantView(v.Id, v.Sku, v.Barcode,
                v.IsActive,
                v.AttributeValues.OrderBy(a => a.AttributeValue.AttributeDefinition.Name)
                    .Select(a => new VariantOptionView(a.AttributeValue.AttributeDefinitionId,
                        a.AttributeValue.AttributeDefinition.Name, a.AttributeValueId, a.AttributeValue.Value))
                    .ToArray(),
                v.CompanyOffers.FirstOrDefault(o => o.CompanyId == companyId) is { } offer
                    ? View(offer, now) : null)).ToArray(), p.IsPublished)).ToArray();
    }

    public async Task<IReadOnlyList<CompanyOfferView>> ListAsync(int companyId, int productId, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return (await store.ListAsync(companyId, productId, ct)).Select(x => View(x, now)).ToArray();
    }

    public async Task<Outcome<CompanyOfferView>> UpsertAsync(int companyId, int productId, Guid variantId,
        CompanyOfferInput input, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        if (ValidateDiscount(input, now) is { } invalid) return invalid;

        await using var tx = await store.BeginSerializableAsync(ct);
        if (!await store.CompanyBrandMatchesVariantAsync(companyId, productId, variantId, ct))
            return Outcome<CompanyOfferView>.Fail(FailureKind.Invalid, "invalid_company_variant", "CompanyVariantInvalid");
        var offer = await store.FindAsync(companyId, productId, variantId, true, ct);
        if (offer is null)
        {
            offer = new CompanyVariantOffer { CompanyId = companyId, ProductVariantId = variantId };
            store.Add(offer);
        }
        offer.Price = input.Price;
        offer.SetStock(input.StockQuantity, now);
        offer.IsActive = input.IsActive;
        // PUT replaces the whole offer: no DiscountPrice means the Company removed its discount.
        offer.DiscountPrice = input.DiscountPrice;
        offer.DiscountStartsAt = input.DiscountPrice is null ? null : input.DiscountStartsAt;
        offer.DiscountEndsAt = input.DiscountPrice is null ? null : input.DiscountEndsAt;
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<CompanyOfferView>.Fail(FailureKind.Conflict, "duplicate_company_offer", "CompanyOfferDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<CompanyOfferView>.Success(View(offer, now));
    }

    private static Outcome<CompanyOfferView>? ValidateDiscount(CompanyOfferInput input, DateTime now)
    {
        if (input.DiscountPrice is not { } discount)
            return input.DiscountStartsAt is null && input.DiscountEndsAt is null ? null
                : Outcome<CompanyOfferView>.Fail(FailureKind.Invalid, "discount_price_required", "DiscountPriceRequired");
        if (discount <= 0 || discount >= input.Price || decimal.Round(discount, 2) != discount)
            return Outcome<CompanyOfferView>.Fail(FailureKind.Invalid, "invalid_discount_price", "DiscountPriceInvalid");
        if (input.DiscountStartsAt is { } start && input.DiscountEndsAt is { } end && end <= start)
            return Outcome<CompanyOfferView>.Fail(FailureKind.Invalid, "invalid_discount_period", "DiscountPeriodInvalid");
        if (input.DiscountEndsAt is { } ends && ends <= now)
            return Outcome<CompanyOfferView>.Fail(FailureKind.Invalid, "discount_already_ended", "DiscountAlreadyEnded");
        return null;
    }

    public async Task<Outcome<bool>> DeleteAsync(int companyId, int productId, Guid variantId, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var offer = await store.FindAsync(companyId, productId, variantId, true, ct);
        if (offer is null) return Outcome<bool>.Fail(FailureKind.NotFound, "company_offer_not_found", "CompanyOfferNotFound");
        store.Remove(offer);
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Outcome<bool>.Success(true);
    }

    private static CompanyOfferView View(CompanyVariantOffer x, DateTime now) =>
        new(x.CompanyId, x.ProductVariantId, x.Price, x.StockQuantity, x.IsActive,
            x.DiscountPrice, x.DiscountStartsAt, x.DiscountEndsAt,
            x.DiscountPrice is { } discount ? CompanyVariantOffer.CalculateDiscountPercent(x.Price, discount) : null,
            x.HasActiveDiscount(now), x.EffectivePrice(now));
}
