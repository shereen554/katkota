using Ecommerce.Domain.Common;

namespace Ecommerce.Domain.Catalog;

public class Company : IntEntity
{
    public string Name { get; set; } = null!;
    public string? LogoUrl { get; set; }
    public string? Description { get; set; }
    public string? Website { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Days this Company needs to get its part of a confirmed Order to our warehouse. After that the part is late.
    /// </summary>
    public int PreparationDays { get; set; } = 2;

    public ICollection<CompanyBrand> CompanyBrands { get; set; } = new List<CompanyBrand>();
    public ICollection<CompanyUser> Users { get; set; } = new List<CompanyUser>();
    public ICollection<CompanyVariantOffer> VariantOffers { get; set; } = new List<CompanyVariantOffer>();
}
