namespace Ecommerce.Domain.Catalog;

public sealed class CompanyBrand
{
    public int CompanyId { get; set; }
    public int BrandId { get; set; }
    public Company Company { get; set; } = null!;
    public Brand Brand { get; set; } = null!;
}
