namespace Ecommerce.Application.Catalog;

public sealed record AttributeInput(string Name, string? DisplayName, bool IsActive);
public sealed record AttributeView(Guid Id, string Name, string? DisplayName, bool IsActive);
public sealed record AttributeValueInput(string Value, int SortOrder);
public sealed record AttributeValueView(Guid Id, Guid AttributeId, string Value, int SortOrder);
public sealed record VariantInput(string Sku, string? Barcode, bool IsActive, IReadOnlyList<Guid> AttributeValueIds);
public sealed record VariantOptionView(Guid AttributeId, string AttributeName, Guid ValueId, string Value);
public sealed record VariantView(Guid Id, int ProductId, string Sku, string? Barcode,
    bool IsActive, IReadOnlyList<VariantOptionView> Options);
