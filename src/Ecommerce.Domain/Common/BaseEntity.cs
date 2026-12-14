namespace Ecommerce.Domain.Common;

public abstract class AuditedEntity
{
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public bool IsDeleted { get; set; }
}

public abstract class BaseEntity : AuditedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
}

public abstract class IntEntity : AuditedEntity
{
    public int Id { get; set; }
}
