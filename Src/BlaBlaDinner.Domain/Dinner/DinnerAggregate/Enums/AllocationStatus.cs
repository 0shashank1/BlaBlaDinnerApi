using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;

public sealed class AllocationStatus : Enumeration
{
    public static readonly AllocationStatus Reserved = new(1, "RESERVED");
    public static readonly AllocationStatus Released = new(2, "RELEASED");

    private AllocationStatus(int id, string name) : base(id, name) { }
}
