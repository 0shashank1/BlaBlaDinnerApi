using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Reviews.Shared;

/// <summary>
/// Local copy of the IAM role used in a ReviewerRef. The Reviews context references IAM by
/// identity only and does not import the Identity &amp; Access module.
/// </summary>
public sealed class ReviewerRole : Enumeration
{
    public static readonly ReviewerRole Guest = new(1, "GUEST");
    public static readonly ReviewerRole Host = new(2, "HOST");
    public static readonly ReviewerRole Admin = new(3, "ADMIN");
    public static readonly ReviewerRole System = new(4, "SYSTEM");

    private ReviewerRole(int id, string name) : base(id, name) { }
}
