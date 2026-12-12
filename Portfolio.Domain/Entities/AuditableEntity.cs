namespace Portfolio.Domain.Entities;

/// <summary>
/// Represents an auditable entity that tracks creation and modification timestamps.
/// </summary>
public abstract class AuditableEntity : BaseEntity
{
    protected AuditableEntity()
    {
    }

    protected AuditableEntity(Guid id) : base(id)
    {
    }

    public DateTime CreatedUtc { get; private set; }

    public DateTime? ModifiedUtc { get; private set; }
}
