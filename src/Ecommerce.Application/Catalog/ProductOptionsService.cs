using Ecommerce.Application.Common;
using Ecommerce.Domain.Catalog;

namespace Ecommerce.Application.Catalog;

public sealed class ProductOptionsService(IProductOptionsStore store)
{
    public async Task<IReadOnlyList<AttributeView>> ListAttributesAsync(CancellationToken ct) =>
        (await store.ListAttributesAsync(ct)).Select(View).ToArray();
    public async Task<AttributeView?> GetAttributeAsync(Guid id, CancellationToken ct) =>
        (await store.FindAttributeAsync(id, false, ct)) is { } x ? View(x) : null;

    public async Task<Outcome<AttributeView>> CreateAttributeAsync(AttributeInput input, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var name = input.Name.Trim();
        if (await store.AttributeNameExistsAsync(name, Guid.Empty, ct))
            return Outcome<AttributeView>.Fail(FailureKind.Conflict, "duplicate_attribute", "AttributeDuplicate");
        var x = new AttributeDefinition { Name = name, DisplayName = input.DisplayName?.Trim(), IsActive = input.IsActive };
        store.Add(x);
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<AttributeView>.Fail(FailureKind.Conflict, "duplicate_attribute", "AttributeDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<AttributeView>.Success(View(x));
    }

    public async Task<Outcome<AttributeView>> UpdateAttributeAsync(Guid id, AttributeInput input, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var x = await store.FindAttributeAsync(id, true, ct);
        if (x is null) return Outcome<AttributeView>.Fail(FailureKind.NotFound, "attribute_not_found", "AttributeNotFound");
        var name = input.Name.Trim();
        if (await store.AttributeNameExistsAsync(name, id, ct))
            return Outcome<AttributeView>.Fail(FailureKind.Conflict, "duplicate_attribute", "AttributeDuplicate");
        x.Name = name;
        x.DisplayName = input.DisplayName?.Trim();
        x.IsActive = input.IsActive;
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<AttributeView>.Fail(FailureKind.Conflict, "duplicate_attribute", "AttributeDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<AttributeView>.Success(View(x));
    }

    public async Task<Outcome<bool>> DeleteAttributeAsync(Guid id, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var x = await store.FindAttributeAsync(id, true, ct);
        if (x is null) return Outcome<bool>.Fail(FailureKind.NotFound, "attribute_not_found", "AttributeNotFound");
        if (await store.AttributeHasValuesAsync(id, ct))
            return Outcome<bool>.Fail(FailureKind.Conflict, "attribute_in_use", "AttributeInUse");
        store.Remove(x);
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Outcome<bool>.Success(true);
    }

    public async Task<Outcome<IReadOnlyList<AttributeValueView>>> ListValuesAsync(Guid attributeId, CancellationToken ct)
    {
        if (await store.FindAttributeAsync(attributeId, false, ct) is null)
            return Outcome<IReadOnlyList<AttributeValueView>>.Fail(FailureKind.NotFound, "attribute_not_found", "AttributeNotFound");
        return Outcome<IReadOnlyList<AttributeValueView>>.Success(
            (await store.ListValuesAsync(attributeId, ct)).Select(View).ToArray());
    }

    public async Task<Outcome<AttributeValueView>> GetValueAsync(Guid attributeId, Guid valueId, CancellationToken ct)
    {
        var x = await store.FindValueAsync(valueId, false, ct);
        return x is null || x.AttributeDefinitionId != attributeId
            ? Outcome<AttributeValueView>.Fail(FailureKind.NotFound, "value_not_found", "ValueNotFound")
            : Outcome<AttributeValueView>.Success(View(x));
    }

    public async Task<Outcome<AttributeValueView>> CreateValueAsync(Guid attributeId, AttributeValueInput input, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        if (await store.FindAttributeAsync(attributeId, false, ct) is null)
            return Outcome<AttributeValueView>.Fail(FailureKind.NotFound, "attribute_not_found", "AttributeNotFound");
        var value = input.Value.Trim();
        if (await store.ValueExistsAsync(attributeId, value, Guid.Empty, ct))
            return Outcome<AttributeValueView>.Fail(FailureKind.Conflict, "duplicate_value", "ValueDuplicate");
        var x = new AttributeValue { AttributeDefinitionId = attributeId, Value = value, SortOrder = input.SortOrder };
        store.Add(x);
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<AttributeValueView>.Fail(FailureKind.Conflict, "duplicate_value", "ValueDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<AttributeValueView>.Success(View(x));
    }

    public async Task<Outcome<AttributeValueView>> UpdateValueAsync(Guid attributeId, Guid valueId, AttributeValueInput input, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var x = await store.FindValueAsync(valueId, true, ct);
        if (x is null || x.AttributeDefinitionId != attributeId)
            return Outcome<AttributeValueView>.Fail(FailureKind.NotFound, "value_not_found", "ValueNotFound");
        var value = input.Value.Trim();
        if (await store.ValueExistsAsync(attributeId, value, valueId, ct))
            return Outcome<AttributeValueView>.Fail(FailureKind.Conflict, "duplicate_value", "ValueDuplicate");
        x.Value = value;
        x.SortOrder = input.SortOrder;
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<AttributeValueView>.Fail(FailureKind.Conflict, "duplicate_value", "ValueDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<AttributeValueView>.Success(View(x));
    }

    public async Task<Outcome<bool>> DeleteValueAsync(Guid attributeId, Guid valueId, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var x = await store.FindValueAsync(valueId, true, ct);
        if (x is null || x.AttributeDefinitionId != attributeId)
            return Outcome<bool>.Fail(FailureKind.NotFound, "value_not_found", "ValueNotFound");
        if (await store.ValueInUseAsync(valueId, ct))
            return Outcome<bool>.Fail(FailureKind.Conflict, "value_in_use", "ValueInUse");
        store.Remove(x);
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Outcome<bool>.Success(true);
    }

    public async Task<Outcome<IReadOnlyList<VariantView>>> ListVariantsAsync(int productId, CancellationToken ct)
    {
        if (!await store.ProductExistsAsync(productId, ct))
            return Outcome<IReadOnlyList<VariantView>>.Fail(FailureKind.NotFound, "product_not_found", "ProductNotFound");
        return Outcome<IReadOnlyList<VariantView>>.Success(
            (await store.ListVariantsAsync(productId, ct)).Select(View).ToArray());
    }

    public async Task<VariantView?> GetVariantAsync(int productId, Guid variantId, CancellationToken ct) =>
        (await store.FindVariantAsync(productId, variantId, false, ct)) is { } x ? View(x) : null;

    public async Task<Outcome<VariantView>> CreateVariantAsync(int productId, VariantInput input, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        if (!await store.ProductExistsAsync(productId, ct))
            return Outcome<VariantView>.Fail(FailureKind.NotFound, "product_not_found", "ProductNotFound");
        var validation = await ValidateVariantAsync(productId, Guid.Empty, input, ct);
        if (validation.Error is { } error) return new(null, error);
        var x = new ProductVariant { ProductId = productId };
        Apply(x, input, validation.Values!);
        store.Add(x);
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<VariantView>.Fail(FailureKind.Conflict, "duplicate_variant", "VariantDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<VariantView>.Success(View(x, validation.Values!));
    }

    public async Task<Outcome<VariantView>> UpdateVariantAsync(int productId, Guid variantId, VariantInput input, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var x = await store.FindVariantAsync(productId, variantId, true, ct);
        if (x is null) return Outcome<VariantView>.Fail(FailureKind.NotFound, "variant_not_found", "VariantNotFound");
        var validation = await ValidateVariantAsync(productId, variantId, input, ct);
        if (validation.Error is { } error) return new(null, error);
        var requested = validation.Values!.Select(v => v.Id).ToHashSet();
        var removed = x.AttributeValues.Where(v => !requested.Contains(v.AttributeValueId)).ToArray();
        store.RemoveLinks(removed);
        foreach (var link in removed) x.AttributeValues.Remove(link);
        ApplyFields(x, input);
        foreach (var value in validation.Values!.Where(v => x.AttributeValues.All(a => a.AttributeValueId != v.Id)))
            x.AttributeValues.Add(new VariantAttributeValue { ProductVariantId = x.Id,
                AttributeValueId = value.Id });
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<VariantView>.Fail(FailureKind.Conflict, "duplicate_variant", "VariantDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<VariantView>.Success(View(x, validation.Values!));
    }

    public async Task<Outcome<bool>> DeleteVariantAsync(int productId, Guid variantId, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var x = await store.FindVariantAsync(productId, variantId, true, ct);
        if (x is null) return Outcome<bool>.Fail(FailureKind.NotFound, "variant_not_found", "VariantNotFound");
        if (await store.VariantInUseAsync(variantId, ct))
            return Outcome<bool>.Fail(FailureKind.Conflict, "variant_in_use", "VariantInUse");
        store.RemoveLinks(x.AttributeValues);
        store.Remove(x);
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Outcome<bool>.Success(true);
    }

    private async Task<(IReadOnlyList<AttributeValue>? Values, Failure? Error)> ValidateVariantAsync(
        int productId, Guid exceptId, VariantInput input, CancellationToken ct)
    {
        var ids = input.AttributeValueIds;
        if (ids.Count > 20 || ids.Distinct().Count() != ids.Count)
            return (null, new(FailureKind.Invalid, "invalid_options", "VariantOptionsInvalid"));
        var values = await store.FindValuesAsync(ids, ct);
        if (values.Count != ids.Count || values.Any(x => !x.AttributeDefinition.IsActive) ||
            values.Select(x => x.AttributeDefinitionId).Distinct().Count() != values.Count)
            return (null, new(FailureKind.Invalid, "invalid_options", "VariantOptionsInvalid"));
        if (await store.SkuExistsAsync(input.Sku.Trim(), exceptId, ct))
            return (null, new(FailureKind.Conflict, "duplicate_sku", "VariantDuplicate"));
        if (!string.IsNullOrWhiteSpace(input.Barcode) && await store.BarcodeExistsAsync(input.Barcode.Trim(), exceptId, ct))
            return (null, new(FailureKind.Conflict, "duplicate_barcode", "VariantDuplicate"));
        if (await store.SelectionExistsAsync(productId, exceptId, ids, ct))
            return (null, new(FailureKind.Conflict, "duplicate_selection", "VariantDuplicate"));
        return (values, null);
    }

    private static void Apply(ProductVariant x, VariantInput input, IReadOnlyList<AttributeValue> values)
    {
        ApplyFields(x, input);
        foreach (var value in values)
            x.AttributeValues.Add(new VariantAttributeValue { ProductVariantId = x.Id,
                AttributeValueId = value.Id });
    }

    private static void ApplyFields(ProductVariant x, VariantInput input)
    {
        x.Sku = input.Sku.Trim();
        x.Barcode = string.IsNullOrWhiteSpace(input.Barcode) ? null : input.Barcode.Trim();
        x.IsActive = input.IsActive;
    }

    private static AttributeView View(AttributeDefinition x) => new(x.Id, x.Name, x.DisplayName, x.IsActive);
    private static AttributeValueView View(AttributeValue x) => new(x.Id, x.AttributeDefinitionId, x.Value, x.SortOrder);
    private static VariantView View(ProductVariant x) => View(x, x.AttributeValues.Select(y => y.AttributeValue).ToArray());
    private static VariantView View(ProductVariant x, IReadOnlyList<AttributeValue> values) =>
        new(x.Id, x.ProductId, x.Sku, x.Barcode, x.IsActive,
            values.OrderBy(v => v.AttributeDefinition.Name).ThenBy(v => v.Value)
                .Select(v => new VariantOptionView(v.AttributeDefinitionId, v.AttributeDefinition.Name, v.Id, v.Value)).ToArray());
}
