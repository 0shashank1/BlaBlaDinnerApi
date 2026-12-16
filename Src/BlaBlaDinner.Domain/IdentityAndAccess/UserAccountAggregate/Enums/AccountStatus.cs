using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Enums;

public sealed class AccountStatus : Enumeration
{
    public static readonly AccountStatus Active = new(1, "ACTIVE");
    public static readonly AccountStatus Suspended = new(2, "SUSPENDED");

    private AccountStatus(int id, string name) : base(id, name)
    {
    }
}
