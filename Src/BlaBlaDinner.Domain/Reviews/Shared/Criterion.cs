using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Reviews.Shared;

/// <summary>
/// Optional per-subject review criterion. Vocabulary is shared; which criteria are allowed
/// depends on <see cref="SubjectType"/>.
/// </summary>
public sealed class Criterion : Enumeration
{
    public static readonly Criterion Food = new(1, "FOOD");
    public static readonly Criterion Ambience = new(2, "AMBIENCE");
    public static readonly Criterion Value = new(3, "VALUE");
    public static readonly Criterion Hospitality = new(4, "HOSPITALITY");
    public static readonly Criterion Communication = new(5, "COMMUNICATION");
    public static readonly Criterion Cleanliness = new(6, "CLEANLINESS");
    public static readonly Criterion Taste = new(7, "TASTE");
    public static readonly Criterion Variety = new(8, "VARIETY");
    public static readonly Criterion Accuracy = new(9, "ACCURACY");
    public static readonly Criterion Respect = new(10, "RESPECT");
    public static readonly Criterion Punctuality = new(11, "PUNCTUALITY");

    private Criterion(int id, string name) : base(id, name) { }

    /// <summary>I-REV-5: criteria must belong to the reviewed subject type.</summary>
    public static IReadOnlyList<Criterion> AllowedFor(SubjectType subjectType)
    {
        if (subjectType == SubjectType.Dinner) return [Food, Ambience, Value];
        if (subjectType == SubjectType.Host) return [Hospitality, Communication, Cleanliness];
        if (subjectType == SubjectType.Menu) return [Taste, Variety, Accuracy];
        if (subjectType == SubjectType.Guest) return [Respect, Punctuality, Communication];
        throw new ArgumentOutOfRangeException(nameof(subjectType), subjectType, "Unknown subject type.");
    }

    public bool IsAllowedFor(SubjectType subjectType) => AllowedFor(subjectType).Contains(this);
}
