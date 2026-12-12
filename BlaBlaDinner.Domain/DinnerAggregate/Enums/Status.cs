using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.DinnerAggregate.Enums;


public sealed class Status : Enumeration
{
    public static readonly Status Pending = new(1, "Upcoming");
    public static readonly Status Confirmed = new(2, "InProgress");
    public static readonly Status Shipped = new(3, "Ended");
    public static readonly Status Cancelled = new(4, "Cancelled");

    private Status(int id, string name)
        : base(id, name)
    {
    }
}
