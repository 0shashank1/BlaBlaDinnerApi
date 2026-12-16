using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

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

    public static ErrorOr<SubjectRef> Create(SubjectType type, Guid id) => id == Guid.Empty
        ? Errors.Review.Invalid("Subject id", "Subject id cannot be empty.")
        : new SubjectRef(type, id);

    public static SubjectRef Rehydrate(SubjectType type, Guid id) => new(type, id);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Type;
        yield return Id;
    }

    public override string ToString() => $"{Type.Name}#{Id}";
}
