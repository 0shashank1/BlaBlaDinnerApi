using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Enums;

/// <summary>
/// Roles held by one account (I-IAM-2). Serialisation uses the UPPER_SNAKE_CASE Name.
/// </summary>
public sealed class Role : Enumeration
{
    public static readonly Role Guest = new(1, "GUEST");
    public static readonly Role Host = new(2, "HOST");
    public static readonly Role Admin = new(3, "ADMIN");

    private Role(int id, string name) : base(id, name)
    {
    }
}
