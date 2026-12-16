using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Reviews.Shared;

/// <summary>The four entities that can be reviewed by one generic Review aggregate.</summary>
public sealed class SubjectType : Enumeration
{
    public static readonly SubjectType Dinner = new(1, "DINNER");
    public static readonly SubjectType Host = new(2, "HOST");
    public static readonly SubjectType Menu = new(3, "MENU");
    public static readonly SubjectType Guest = new(4, "GUEST");

    private SubjectType(int id, string name) : base(id, name) { }
}
