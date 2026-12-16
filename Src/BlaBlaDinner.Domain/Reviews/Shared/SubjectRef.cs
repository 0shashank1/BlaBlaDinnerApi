using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Reviews.Shared;

/// <summary>Identity-only reference to the reviewed subject (DINNER/HOST/MENU/GUEST).</summary>
public sealed class SubjectRef : ValueObject
{
    public SubjectType Type { get; }
    public Guid Id { get; }

    private SubjectRef(SubjectType type, Guid id)
    {
        Type = type;
        Id = id;
    }

    public static SubjectRef Create(SubjectType type, Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Subject id cannot be empty.", nameof(id));
        }

        return new SubjectRef(type, id);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Type;
        yield return Id;
    }

    public override string ToString() => $"{Type.Name}#{Id}";
}
