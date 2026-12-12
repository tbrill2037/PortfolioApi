namespace Portfolio.Domain.Entities;

/// <summary>
/// Represents the base class for all domain entities, providing a unique identifier.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; private set; }

    protected BaseEntity() => Id = Guid.NewGuid();

    protected BaseEntity(Guid id) => Id = id;
}
