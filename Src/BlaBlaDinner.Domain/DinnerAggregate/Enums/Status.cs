using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.DinnerAggregate.Enums;


public sealed class Status : Enumeration
{
    public static readonly Status Upcoming = new(1, "Upcoming");
    public static readonly Status InProgress = new(2, "InProgress");
    public static readonly Status Ended = new(3, "Ended");
    public static readonly Status Cancelled = new(4, "Cancelled");

    private Status(int id, string name)
        : base(id, name)
    {
    }
}
