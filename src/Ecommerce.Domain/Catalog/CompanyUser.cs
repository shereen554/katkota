namespace Ecommerce.Domain.Catalog;

public sealed class CompanyUser
{
    public int CompanyId { get; set; }
    public Guid UserId { get; set; }
    public Company Company { get; set; } = null!;
}
