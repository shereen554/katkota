using Ecommerce.Application.Common;
using Ecommerce.Domain.Catalog;

namespace Ecommerce.Application.Catalog;

public interface ICompanyOffersStore
{
    Task<IApplicationTransaction> BeginSerializableAsync(CancellationToken ct);
    Task<bool> CompanyBrandMatchesVariantAsync(int companyId, int productId, Guid variantId, CancellationToken ct);
    Task<IReadOnlyList<CompanyVariantOffer>> ListAsync(int companyId, int productId, CancellationToken ct);

    /// <summary>
    /// Non-deleted products the Company may offer (unbranded, or Brand linked to the Company), sorted by name,
    /// with their variants, options and only this Company's offers. Null filters are ignored; search is a
    /// normalized name/SKU fragment; categoryIds limits to those Categories.
    /// </summary>
    Task<IReadOnlyList<Product>> ListCatalogAsync(int companyId, string? search, int? brandId,
        IReadOnlyCollection<int>? categoryIds, bool? hasOffer, int skip, int take, CancellationToken ct);
    Task<CompanyVariantOffer?> FindAsync(int companyId, int productId, Guid variantId, bool tracking, CancellationToken ct);
    void Add(CompanyVariantOffer offer);
    void Remove(CompanyVariantOffer offer);
    Task SaveAsync(CancellationToken ct);
}
