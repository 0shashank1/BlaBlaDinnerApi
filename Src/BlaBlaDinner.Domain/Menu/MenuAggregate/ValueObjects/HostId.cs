using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

/// <summary>
/// Local typed reference to the host who owns the menu. Cross-context references are by
/// identity only, so the Menu context does not depend on Profiles.
/// </summary>
public sealed class HostId : ValueObject
{
    public Guid Value { get; }

    private HostId(Guid value)
    {
        Value = value;
    }

    public static HostId Create(Guid hostId)
    {
        if (hostId == Guid.Empty)
        {
            throw new ArgumentException("Host id cannot be empty.", nameof(hostId));
        }

        return new HostId(hostId);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();
}
