using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Reviews.Shared;

public sealed class ReviewStatus : Enumeration
{
    public static readonly ReviewStatus Published = new(1, "PUBLISHED");
    public static readonly ReviewStatus Hidden = new(2, "HIDDEN");

    private ReviewStatus(int id, string name) : base(id, name) { }
}
