using Ecommerce.Domain.Common;

namespace Ecommerce.Domain.Catalog;

public class Category : IntEntity
{
    public int? ParentCategoryId { get; set; }

    public string Name { get; set; } = null!;
    public string SearchName { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public Category? ParentCategory { get; set; }
    public ICollection<Category> Children { get; set; } = new List<Category>();

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
