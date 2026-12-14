using Ecommerce.Domain.Catalog;
using Ecommerce.Application.Common;

namespace Ecommerce.Application.Catalog;

public interface ICatalogStore
{
    Task<IApplicationTransaction> BeginSerializableAsync(CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
    void Add<T>(T entity) where T : class;
    void Remove<T>(T entity) where T : class;

    Task<IReadOnlyList<Company>> ListCompaniesAsync(CancellationToken ct);
    Task<Company?> FindCompanyAsync(int id, bool tracking, CancellationToken ct);
    Task<bool> CompanyNameExistsAsync(string name, int exceptId, CancellationToken ct);
    Task<bool> CompanyHasBrandsAsync(int id, CancellationToken ct);
    Task<bool> CompanyBrandExistsAsync(int companyId, int brandId, CancellationToken ct);
    Task<bool> CompanyBrandHasOffersAsync(int companyId, int brandId, CancellationToken ct);

    Task<IReadOnlyList<Brand>> ListBrandsAsync(int? companyId, CancellationToken ct);
    Task<Brand?> FindBrandAsync(int id, bool tracking, CancellationToken ct);
    Task<Brand?> FindBrandByNameAsync(string name, bool tracking, CancellationToken ct);
    Task<bool> BrandNameExistsAsync(string name, int exceptId, CancellationToken ct);
    Task<bool> BrandHasCompaniesAsync(int id, CancellationToken ct);
    Task<bool> BrandHasProductsAsync(int id, CancellationToken ct);

    Task<IReadOnlyList<Category>> ListCategoriesAsync(string? search, CancellationToken ct);
    Task<Category?> FindCategoryAsync(int id, bool tracking, CancellationToken ct);
    Task<bool> CategorySlugExistsAsync(string slug, int exceptId, CancellationToken ct);
    Task<bool> CategoryHasChildrenOrProductsAsync(int id, CancellationToken ct);

    /// <summary>One page sorted by name and ID, plus the number of matching Products on all pages.</summary>
    Task<(int Total, IReadOnlyList<Product> Items)> ListProductsAsync(int? categoryId, string? search, int skip, int take,
        CancellationToken ct);
    Task<Product?> FindProductAsync(int id, bool tracking, CancellationToken ct);
    Task<bool> ProductSlugExistsAsync(string slug, int exceptId, CancellationToken ct);
    Task<bool> ProductHasVariantsOrImagesAsync(int id, CancellationToken ct);
    Task<bool> ProductHasOffersAsync(int id, CancellationToken ct);

    /// <summary>Tracked product with its Category and Brand, for publish readiness checks.</summary>
    Task<Product?> FindProductWithRelationsAsync(int id, CancellationToken ct);
    Task<bool> ProductHasActiveVariantAsync(int id, CancellationToken ct);

    Task<IReadOnlyList<ProductImage>> ListProductImagesAsync(int productId, bool tracking, CancellationToken ct);
    Task<bool> VariantBelongsToProductAsync(Guid variantId, int productId, CancellationToken ct);
}
