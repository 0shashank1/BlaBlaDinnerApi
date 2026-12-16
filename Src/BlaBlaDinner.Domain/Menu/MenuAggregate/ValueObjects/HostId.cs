using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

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

    public static ErrorOr<HostId> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || !Guid.TryParse(value, out var hostId))
        {
            return Errors.Menu.Invalid("Host id", "Host id must be a valid UUID.");
        }

        return Create(hostId);
    }

    public static ErrorOr<HostId> Create(Guid hostId)
    {
        if (hostId == Guid.Empty)
        {
            return Errors.Menu.Invalid("Host id", "Host id cannot be empty.");
        }

        return new HostId(hostId);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static HostId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();
}
