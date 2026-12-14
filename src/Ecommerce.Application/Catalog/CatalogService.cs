using Ecommerce.Application.Common;
using Ecommerce.Domain.Catalog;

namespace Ecommerce.Application.Catalog;

public sealed class CatalogService(ICatalogStore store, TimeProvider clock, IFileStorage files)
{
    public async Task<IReadOnlyList<CompanyView>> ListCompaniesAsync(CancellationToken ct) =>
        (await store.ListCompaniesAsync(ct)).Select(ToView).ToArray();

    public async Task<CompanyView?> GetCompanyAsync(int id, CancellationToken ct) =>
        (await store.FindCompanyAsync(id, false, ct)) is { } value ? ToView(value) : null;

    public async Task<Outcome<CompanyView>> CreateCompanyAsync(CompanyInput input, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var name = input.Name.Trim();
        if (await store.CompanyNameExistsAsync(name, 0, ct))
            return Outcome<CompanyView>.Fail(FailureKind.Conflict, "duplicate_company", "CompanyNameDuplicate");
        var company = new Company();
        Apply(company, input);
        store.Add(company);
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<CompanyView>.Fail(FailureKind.Conflict, "duplicate_company", "CompanyNameDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<CompanyView>.Success(ToView(company));
    }

    public async Task<Outcome<CompanyView>> UpdateCompanyAsync(int id, CompanyInput input, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var company = await store.FindCompanyAsync(id, true, ct);
        if (company is null) return Outcome<CompanyView>.Fail(FailureKind.NotFound, "company_not_found", "CompanyNotFound");
        if (await store.CompanyNameExistsAsync(input.Name.Trim(), id, ct))
            return Outcome<CompanyView>.Fail(FailureKind.Conflict, "duplicate_company", "CompanyNameDuplicate");
        Apply(company, input);
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<CompanyView>.Fail(FailureKind.Conflict, "duplicate_company", "CompanyNameDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<CompanyView>.Success(ToView(company));
    }

    public async Task<Outcome<bool>> DeleteCompanyAsync(int id, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var company = await store.FindCompanyAsync(id, true, ct);
        if (company is null) return Outcome<bool>.Fail(FailureKind.NotFound, "company_not_found", "CompanyNotFound");
        if (await store.CompanyHasBrandsAsync(id, ct))
            return Outcome<bool>.Fail(FailureKind.Conflict, "company_in_use", "CompanyInUse");
        store.Remove(company);
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Outcome<bool>.Success(true);
    }

    public async Task<IReadOnlyList<BrandView>> ListBrandsAsync(int? companyId, CancellationToken ct) =>
        (await store.ListBrandsAsync(companyId, ct)).Select(ToView).ToArray();

    public async Task<BrandView?> GetBrandAsync(int id, CancellationToken ct) =>
        (await store.FindBrandAsync(id, false, ct)) is { } value ? ToView(value) : null;

    public async Task<Outcome<BrandView>> CreateBrandAsync(BrandInput input, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var error = await ValidateBrandAsync(0, input, ct);
        if (error is not null) return new(null, error);
        var brand = new Brand();
        Apply(brand, input);
        brand.CompanyBrands.Add(new CompanyBrand { CompanyId = input.CompanyId });
        store.Add(brand);
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<BrandView>.Fail(FailureKind.Conflict, "duplicate_brand", "BrandNameDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<BrandView>.Success(ToView(brand));
    }

    public async Task<Outcome<BrandView>> CreateOrLinkBrandAsync(BrandInput input, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        if (string.IsNullOrWhiteSpace(input.Name))
            return Outcome<BrandView>.Fail(FailureKind.Invalid, "invalid_brand_name", "BrandNameRequired");
        if (await store.FindCompanyAsync(input.CompanyId, false, ct) is null)
            return Outcome<BrandView>.Fail(FailureKind.Invalid, "invalid_company", "BrandCompanyInvalid");
        var brand = await store.FindBrandByNameAsync(input.Name, true, ct);
        if (brand is null)
        {
            brand = new Brand();
            Apply(brand, input);
            brand.CompanyBrands.Add(new CompanyBrand { CompanyId = input.CompanyId });
            store.Add(brand);
        }
        else if (brand.CompanyBrands.All(x => x.CompanyId != input.CompanyId))
            brand.CompanyBrands.Add(new CompanyBrand { BrandId = brand.Id, CompanyId = input.CompanyId });
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<BrandView>.Fail(FailureKind.Conflict, "duplicate_brand", "BrandNameDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<BrandView>.Success(ToView(brand));
    }

    public async Task<Outcome<BrandView>> UpdateBrandAsync(int id, BrandInput input, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var brand = await store.FindBrandAsync(id, true, ct);
        if (brand is null) return Outcome<BrandView>.Fail(FailureKind.NotFound, "brand_not_found", "BrandNotFound");
        var error = await ValidateBrandAsync(id, input, ct);
        if (error is not null) return new(null, error);
        Apply(brand, input);
        if (!brand.CompanyBrands.Any(x => x.CompanyId == input.CompanyId))
            brand.CompanyBrands.Add(new CompanyBrand { CompanyId = input.CompanyId, BrandId = id });
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<BrandView>.Fail(FailureKind.Conflict, "duplicate_brand", "BrandNameDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<BrandView>.Success(ToView(brand));
    }

    public async Task<Outcome<bool>> DeleteBrandAsync(int id, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var brand = await store.FindBrandAsync(id, true, ct);
        if (brand is null) return Outcome<bool>.Fail(FailureKind.NotFound, "brand_not_found", "BrandNotFound");
        if (await store.BrandHasProductsAsync(id, ct) || await store.BrandHasCompaniesAsync(id, ct))
            return Outcome<bool>.Fail(FailureKind.Conflict, "brand_in_use", "BrandInUse");
        store.Remove(brand);
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Outcome<bool>.Success(true);
    }

    private async Task<Failure?> ValidateBrandAsync(int id, BrandInput input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.Name))
            return new(FailureKind.Invalid, "invalid_brand_name", "BrandNameRequired");
        if (await store.FindCompanyAsync(input.CompanyId, false, ct) is null)
            return new(FailureKind.Invalid, "invalid_company", "BrandCompanyInvalid");
        if (await store.BrandNameExistsAsync(input.Name.Trim(), id, ct))
            return new(FailureKind.Conflict, "duplicate_brand", "BrandNameDuplicate");
        return null;
    }

    public async Task<Outcome<BrandView>> LinkBrandAsync(int brandId, int companyId, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var brand = await store.FindBrandAsync(brandId, true, ct);
        if (brand is null) return Outcome<BrandView>.Fail(FailureKind.NotFound, "brand_not_found", "BrandNotFound");
        if (await store.FindCompanyAsync(companyId, false, ct) is null)
            return Outcome<BrandView>.Fail(FailureKind.Invalid, "invalid_company", "BrandCompanyInvalid");
        if (await store.CompanyBrandExistsAsync(companyId, brandId, ct))
            return Outcome<BrandView>.Success(ToView(brand));
        brand.CompanyBrands.Add(new CompanyBrand { CompanyId = companyId, BrandId = brandId });
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<BrandView>.Fail(FailureKind.Conflict, "duplicate_company_brand", "BrandNameDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<BrandView>.Success(ToView(brand));
    }

    public async Task<Outcome<bool>> UnlinkBrandAsync(int brandId, int companyId, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var brand = await store.FindBrandAsync(brandId, true, ct);
        if (brand is null) return Outcome<bool>.Fail(FailureKind.NotFound, "brand_not_found", "BrandNotFound");
        var link = brand.CompanyBrands.SingleOrDefault(x => x.CompanyId == companyId);
        if (link is null) return Outcome<bool>.Fail(FailureKind.NotFound, "company_brand_not_found", "BrandNotFound");
        if (await store.CompanyBrandHasOffersAsync(companyId, brandId, ct))
            return Outcome<bool>.Fail(FailureKind.Conflict, "company_brand_in_use", "BrandInUse");
        store.Remove(link);
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Outcome<bool>.Success(true);
    }

    public async Task<IReadOnlyList<CategoryView>> ListCategoriesAsync(string? search, CancellationToken ct) =>
        (await store.ListCategoriesAsync(NormalizeSearch(search), ct)).Select(ToView).ToArray();

    public async Task<CategoryView?> GetCategoryAsync(int id, CancellationToken ct) =>
        (await store.FindCategoryAsync(id, false, ct)) is { } value ? ToView(value) : null;

    public async Task<Outcome<CategoryView>> CreateCategoryAsync(CategoryInput input, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var error = await ValidateCategoryAsync(0, input, ct);
        if (error is not null) return new(null, error);
        var category = new Category();
        Apply(category, input);
        store.Add(category);
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<CategoryView>.Fail(FailureKind.Conflict, "duplicate_slug", "CategorySlugDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<CategoryView>.Success(ToView(category));
    }

    public async Task<Outcome<CategoryView>> UpdateCategoryAsync(int id, CategoryInput input, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var category = await store.FindCategoryAsync(id, true, ct);
        if (category is null) return Outcome<CategoryView>.Fail(FailureKind.NotFound, "category_not_found", "CategoryNotFound");
        var error = await ValidateCategoryAsync(id, input, ct);
        if (error is not null) return new(null, error);
        Apply(category, input);
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<CategoryView>.Fail(FailureKind.Conflict, "duplicate_slug", "CategorySlugDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<CategoryView>.Success(ToView(category));
    }

    public async Task<Outcome<bool>> DeleteCategoryAsync(int id, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var category = await store.FindCategoryAsync(id, true, ct);
        if (category is null) return Outcome<bool>.Fail(FailureKind.NotFound, "category_not_found", "CategoryNotFound");
        if (await store.CategoryHasChildrenOrProductsAsync(id, ct))
            return Outcome<bool>.Fail(FailureKind.Conflict, "category_in_use", "CategoryInUse");
        store.Remove(category);
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Outcome<bool>.Success(true);
    }

    private async Task<Failure?> ValidateCategoryAsync(int id, CategoryInput input, CancellationToken ct)
    {
        if (await store.CategorySlugExistsAsync(input.Slug.Trim().ToLowerInvariant(), id, ct))
            return new(FailureKind.Conflict, "duplicate_slug", "CategorySlugDuplicate");
        var parentId = input.ParentCategoryId;
        var visited = new HashSet<int> { id };
        while (parentId.HasValue)
        {
            if (!visited.Add(parentId.Value))
                return new(FailureKind.Invalid, "category_cycle", "CategoryCycle");
            var parent = await store.FindCategoryAsync(parentId.Value, false, ct);
            if (parent is null)
                return new(FailureKind.Invalid, "invalid_parent", "CategoryParentInvalid");
            parentId = parent.ParentCategoryId;
        }
        return null;
    }

    public async Task<(IReadOnlyList<ProductView> Items, int Total)> ListProductsAsync(int? categoryId, string? search,
        int page, int pageSize, CancellationToken ct)
    {
        var (total, items) = await store.ListProductsAsync(categoryId, NormalizeSearch(search), (page - 1) * pageSize,
            pageSize, ct);
        return (items.Select(ToView).ToArray(), total);
    }

    private static string? NormalizeSearch(string? search) =>
        string.IsNullOrWhiteSpace(search) ? null : ArabicSearch.Normalize(search);

    public async Task<ProductView?> GetProductAsync(int id, CancellationToken ct) =>
        (await store.FindProductAsync(id, false, ct)) is { } value ? ToView(value) : null;

    public async Task<Outcome<ProductView>> CreateProductAsync(ProductInput input, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var error = await ValidateProductAsync(0, input, ct);
        if (error is not null) return new(null, error);
        var product = new Product();
        Apply(product, input);
        store.Add(product);
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<ProductView>.Fail(FailureKind.Conflict, "duplicate_slug", "ProductSlugDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<ProductView>.Success(ToView(product));
    }

    public async Task<Outcome<ProductView>> UpdateProductAsync(int id, ProductInput input, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var product = await store.FindProductAsync(id, true, ct);
        if (product is null) return Outcome<ProductView>.Fail(FailureKind.NotFound, "product_not_found", "ProductNotFound");
        if (product.BrandId != input.BrandId && input.BrandId.HasValue && await store.ProductHasOffersAsync(id, ct))
            return Outcome<ProductView>.Fail(FailureKind.Conflict, "product_in_use", "ProductInUse");
        var error = await ValidateProductAsync(id, input, ct);
        if (error is not null) return new(null, error);
        Apply(product, input);
        try { await store.SaveAsync(ct); }
        catch (DuplicateValueException) { return Outcome<ProductView>.Fail(FailureKind.Conflict, "duplicate_slug", "ProductSlugDuplicate"); }
        await tx.CommitAsync(ct);
        return Outcome<ProductView>.Success(ToView(product));
    }

    public async Task<Outcome<bool>> DeleteProductAsync(int id, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var product = await store.FindProductAsync(id, true, ct);
        if (product is null) return Outcome<bool>.Fail(FailureKind.NotFound, "product_not_found", "ProductNotFound");
        if (await store.ProductHasVariantsOrImagesAsync(id, ct))
            return Outcome<bool>.Fail(FailureKind.Conflict, "product_in_use", "ProductInUse");
        store.Remove(product);
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Outcome<bool>.Success(true);
    }

    private async Task<Failure?> ValidateProductAsync(int id, ProductInput input, CancellationToken ct)
    {
        if (await store.ProductSlugExistsAsync(input.Slug.Trim().ToLowerInvariant(), id, ct))
            return new(FailureKind.Conflict, "duplicate_slug", "ProductSlugDuplicate");
        if (await store.FindCategoryAsync(input.CategoryId, false, ct) is null)
            return new(FailureKind.Invalid, "invalid_category", "ProductCategoryInvalid");
        if (input.BrandId.HasValue && await store.FindBrandAsync(input.BrandId.Value, false, ct) is null)
            return new(FailureKind.Invalid, "invalid_brand", "ProductBrandInvalid");
        return null;
    }

    private static void Apply(Company entity, CompanyInput input)
    {
        entity.Name = input.Name.Trim();
        entity.LogoUrl = input.LogoUrl?.Trim();
        entity.Description = input.Description?.Trim();
        entity.Website = input.Website?.Trim();
        entity.IsActive = input.IsActive;
        entity.PreparationDays = input.PreparationDays;
    }
    private static void Apply(Brand entity, BrandInput input)
    {
        entity.Name = input.Name.Trim();
        entity.LogoUrl = input.LogoUrl?.Trim();
        entity.Description = input.Description?.Trim();
        entity.IsActive = input.IsActive;
    }
    private static void Apply(Category entity, CategoryInput input)
    {
        entity.Name = input.Name.Trim();
        entity.SearchName = ArabicSearch.Normalize(input.Name);
        entity.Slug = input.Slug.Trim().ToLowerInvariant();
        entity.Description = input.Description?.Trim();
        entity.ImageUrl = input.ImageUrl?.Trim();
        entity.ParentCategoryId = input.ParentCategoryId;
        entity.IsActive = input.IsActive;
    }
    private static void Apply(Product entity, ProductInput input)
    {
        entity.Name = input.Name.Trim();
        entity.SearchName = ArabicSearch.Normalize(input.Name);
        entity.Slug = input.Slug.Trim().ToLowerInvariant();
        entity.ShortDescription = input.ShortDescription?.Trim();
        entity.Description = input.Description?.Trim();
        entity.BrandId = input.BrandId;
        entity.CategoryId = input.CategoryId;
        entity.IsActive = input.IsActive;
        entity.IsFeatured = input.IsFeatured;
    }

    private static CompanyView ToView(Company x) => new(x.Id, x.Name, x.LogoUrl, x.Description, x.Website, x.IsActive, x.PreparationDays, x.CreatedAt, x.UpdatedAt);
    private static BrandView ToView(Brand x) => new(x.Id, x.Name, x.LogoUrl, x.Description, x.CompanyBrands.Select(y => y.CompanyId).OrderBy(y => y).ToArray(), x.IsActive, x.CreatedAt, x.UpdatedAt);
    private static CategoryView ToView(Category x) => new(x.Id, x.Name, x.Slug, x.Description, x.ImageUrl, x.ParentCategoryId, x.IsActive, x.CreatedAt, x.UpdatedAt);
    private static ProductView ToView(Product x) => new(x.Id, x.Name, x.Slug, x.ShortDescription, x.Description, x.BrandId, x.CategoryId, x.IsActive, x.IsFeatured, x.CreatedAt, x.UpdatedAt, x.IsPublished, x.PublishedAt);

    /// <summary>
    /// Publish: Customers see the product (when it also has an active Company offer). Ready means the product,
    /// its Category and its Brand (when present) are active and it has at least one active variant.
    /// Images are not required yet (Notion section 5 leaves the main-image rule open).
    /// </summary>
    public async Task<Outcome<ProductView>> PublishProductAsync(int id, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var product = await store.FindProductWithRelationsAsync(id, ct);
        if (product is null) return Outcome<ProductView>.Fail(FailureKind.NotFound, "product_not_found", "ProductNotFound");
        var reasons = new List<string>();
        if (!product.IsActive) reasons.Add("ProductNotReadyInactive");
        if (!product.Category.IsActive) reasons.Add("ProductNotReadyCategory");
        if (product.Brand is { IsActive: false }) reasons.Add("ProductNotReadyBrand");
        if (!await store.ProductHasActiveVariantAsync(id, ct)) reasons.Add("ProductNotReadyVariant");
        if (reasons.Count > 0)
            return new(null, new Failure(FailureKind.Conflict, "product_not_ready", "ProductNotReady", reasons));
        if (!product.IsPublished)
        {
            product.IsPublished = true;
            product.PublishedAt = clock.GetUtcNow().UtcDateTime;
            await store.SaveAsync(ct);
        }
        await tx.CommitAsync(ct);
        return Outcome<ProductView>.Success(ToView(product));
    }

    /// <summary>Hides the product from Customers. Its cart lines become unavailable; past orders do not change.</summary>
    public async Task<Outcome<ProductView>> UnpublishProductAsync(int id, CancellationToken ct)
    {
        var product = await store.FindProductAsync(id, true, ct);
        if (product is null) return Outcome<ProductView>.Fail(FailureKind.NotFound, "product_not_found", "ProductNotFound");
        if (product.IsPublished)
        {
            product.IsPublished = false;
            product.PublishedAt = null;
            await store.SaveAsync(ct);
        }
        return Outcome<ProductView>.Success(ToView(product));
    }

    public async Task<Outcome<IReadOnlyList<ProductImageView>>> ListProductImagesAsync(int productId, CancellationToken ct)
    {
        if (await store.FindProductAsync(productId, false, ct) is null)
            return Outcome<IReadOnlyList<ProductImageView>>.Fail(FailureKind.NotFound, "product_not_found", "ProductNotFound");
        return Outcome<IReadOnlyList<ProductImageView>>.Success(
            (await store.ListProductImagesAsync(productId, false, ct)).Select(ToView).ToArray());
    }

    /// <summary>
    /// Saves an uploaded JPEG/PNG/WebP image (up to 5 MB) on the server and stores its address. The type is checked
    /// from the file's bytes, not its name. The first image of a product becomes its main image; isMain moves it.
    /// </summary>
    public async Task<Outcome<ProductImageView>> AddProductImageAsync(int productId, byte[] content, ProductImageInput input,
        CancellationToken ct)
    {
        if (content.Length == 0)
            return Outcome<ProductImageView>.Fail(FailureKind.Invalid, "image_required", "ImageRequired");
        if (content.Length > ImageFiles.MaxBytes)
            return Outcome<ProductImageView>.Fail(FailureKind.Invalid, "image_too_large", "ImageTooLarge");
        if (ImageFiles.Extension(content) is not { } extension)
            return Outcome<ProductImageView>.Fail(FailureKind.Invalid, "invalid_image_type", "ImageTypeInvalid");
        if (await store.FindProductAsync(productId, false, ct) is null)
            return Outcome<ProductImageView>.Fail(FailureKind.NotFound, "product_not_found", "ProductNotFound");
        if (await ValidateImageAsync(productId, input, ct) is { } invalid) return new(null, invalid);

        var address = await files.SaveAsync(content, $"products/{productId}", extension, ct);
        try
        {
            await using var tx = await store.BeginSerializableAsync(ct);
            if (await store.FindProductAsync(productId, false, ct) is null)
            {
                await files.DeleteAsync(address, ct);
                return Outcome<ProductImageView>.Fail(FailureKind.NotFound, "product_not_found", "ProductNotFound");
            }
            var images = await store.ListProductImagesAsync(productId, true, ct);
            var image = new ProductImage { ProductId = productId, ImageUrl = address };
            Apply(image, input);
            image.IsMain = input.IsMain || images.Count == 0;
            if (image.IsMain)
            {
                foreach (var other in images.Where(x => x.IsMain)) other.IsMain = false;
                await store.SaveAsync(ct); // clear the old main first: one main image per product (unique index)
            }
            store.Add(image);
            await store.SaveAsync(ct);
            await tx.CommitAsync(ct);
            return Outcome<ProductImageView>.Success(ToView(image));
        }
        catch
        {
            await files.DeleteAsync(address, CancellationToken.None); // no record: do not keep the file
            throw;
        }
    }

    /// <summary>PUT replaces the image details (not the file). isMain: false on the current main image keeps it main; make another one main instead.</summary>
    public async Task<Outcome<ProductImageView>> UpdateProductImageAsync(int productId, Guid imageId, ProductImageInput input,
        CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var images = await store.ListProductImagesAsync(productId, true, ct);
        var image = images.SingleOrDefault(x => x.Id == imageId);
        if (image is null) return Outcome<ProductImageView>.Fail(FailureKind.NotFound, "product_image_not_found", "ProductImageNotFound");
        if (await ValidateImageAsync(productId, input, ct) is { } invalid) return new(null, invalid);
        if (input.IsMain && !image.IsMain)
        {
            foreach (var other in images.Where(x => x.IsMain)) other.IsMain = false;
            await store.SaveAsync(ct);
            image.IsMain = true;
        }
        Apply(image, input);
        await store.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Outcome<ProductImageView>.Success(ToView(image));
    }

    /// <summary>Deleting the main image makes the next image (by sortOrder) the main one.</summary>
    public async Task<Outcome<bool>> DeleteProductImageAsync(int productId, Guid imageId, CancellationToken ct)
    {
        await using var tx = await store.BeginSerializableAsync(ct);
        var images = await store.ListProductImagesAsync(productId, true, ct);
        var image = images.SingleOrDefault(x => x.Id == imageId);
        if (image is null) return Outcome<bool>.Fail(FailureKind.NotFound, "product_image_not_found", "ProductImageNotFound");
        var wasMain = image.IsMain;
        image.IsMain = false;
        store.Remove(image);
        await store.SaveAsync(ct);
        if (wasMain && images.Where(x => x.Id != imageId).OrderBy(x => x.SortOrder).ThenBy(x => x.CreatedAt)
                .FirstOrDefault() is { } next)
        {
            next.IsMain = true;
            await store.SaveAsync(ct);
        }
        await tx.CommitAsync(ct);
        await files.DeleteAsync(image.ImageUrl, ct); // uploaded files are removed from the server; old links are left
        return Outcome<bool>.Success(true);
    }

    private async Task<Failure?> ValidateImageAsync(int productId, ProductImageInput input, CancellationToken ct)
    {
        if (input.ProductVariantId is { } variantId && !await store.VariantBelongsToProductAsync(variantId, productId, ct))
            return new(FailureKind.Invalid, "invalid_image_variant", "ImageVariantInvalid");
        return null;
    }

    private static void Apply(ProductImage image, ProductImageInput input)
    {
        image.AltText = string.IsNullOrWhiteSpace(input.AltText) ? null : input.AltText.Trim();
        image.ProductVariantId = input.ProductVariantId;
        image.SortOrder = input.SortOrder;
    }

    private static ProductImageView ToView(ProductImage x) => new(x.Id, x.ProductId, x.ProductVariantId, x.ImageUrl,
        x.AltText, x.IsMain, x.SortOrder, x.CreatedAt, x.UpdatedAt);
}
