using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Reviews.Shared;

public sealed class SlotStatus : Enumeration
{
    public static readonly SlotStatus Open = new(1, "OPEN");
    public static readonly SlotStatus Completed = new(2, "COMPLETED");
    public static readonly SlotStatus Expired = new(3, "EXPIRED");

    private SlotStatus(int id, string name) : base(id, name) { }
}
