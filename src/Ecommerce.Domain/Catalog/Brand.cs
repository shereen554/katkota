using Ecommerce.Domain.Common;

namespace Ecommerce.Domain.Catalog;

public class Brand : IntEntity
{
    public string Name { get; set; } = null!;
    public string NormalizedName { get; private set; } = null!;
    public string? LogoUrl { get; set; }
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<CompanyBrand> CompanyBrands { get; set; } = new List<CompanyBrand>();
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
