using Ecommerce.Application.Common;
using Ecommerce.Domain.Catalog;

namespace Ecommerce.Application.Catalog;

public interface IProductOptionsStore
{
    Task<IApplicationTransaction> BeginSerializableAsync(CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
    void Add<T>(T entity) where T : class;
    void Remove<T>(T entity) where T : class;
    void RemoveLinks(IEnumerable<VariantAttributeValue> links);

    Task<IReadOnlyList<AttributeDefinition>> ListAttributesAsync(CancellationToken ct);
    Task<AttributeDefinition?> FindAttributeAsync(Guid id, bool tracking, CancellationToken ct);
    Task<bool> AttributeNameExistsAsync(string name, Guid exceptId, CancellationToken ct);
    Task<bool> AttributeHasValuesAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<AttributeValue>> ListValuesAsync(Guid attributeId, CancellationToken ct);
    Task<AttributeValue?> FindValueAsync(Guid id, bool tracking, CancellationToken ct);
    Task<bool> ValueExistsAsync(Guid attributeId, string value, Guid exceptId, CancellationToken ct);
    Task<bool> ValueInUseAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<AttributeValue>> FindValuesAsync(IReadOnlyList<Guid> ids, CancellationToken ct);

    Task<bool> ProductExistsAsync(int productId, CancellationToken ct);
    Task<IReadOnlyList<ProductVariant>> ListVariantsAsync(int productId, CancellationToken ct);
    Task<ProductVariant?> FindVariantAsync(int productId, Guid variantId, bool tracking, CancellationToken ct);
    Task<bool> SkuExistsAsync(string sku, Guid exceptId, CancellationToken ct);
    Task<bool> BarcodeExistsAsync(string barcode, Guid exceptId, CancellationToken ct);
    Task<bool> SelectionExistsAsync(int productId, Guid exceptId, IReadOnlyList<Guid> ids, CancellationToken ct);
    Task<bool> VariantInUseAsync(Guid variantId, CancellationToken ct);
}
