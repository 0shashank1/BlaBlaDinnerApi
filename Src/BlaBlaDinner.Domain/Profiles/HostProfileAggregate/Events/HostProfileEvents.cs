using BlaBlaDinner.Domain.Profiles.Events;

namespace BlaBlaDinner.Domain.Profiles.HostProfileAggregate.Events;

public sealed record HostProfileCreated : DomainEvent
{
    public HostProfileCreated(Guid hostId, Guid userId, string displayName, DateTime occurredAtUtc)
    {
        AggregateId = hostId;
        UserId = userId;
        DisplayName = displayName;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid UserId { get; init; }
    public string DisplayName { get; init; }
}

public sealed record HostProfileUpdated : DomainEvent
{
    public HostProfileUpdated(Guid hostId, DateTime occurredAtUtc)
    {
        AggregateId = hostId;
        OccurredAtUtc = occurredAtUtc;
    }
}

public sealed record HostVerified : DomainEvent
{
    public HostVerified(
        Guid hostId, Guid verifiedBy, DateTime occurredAtUtc, string? reason = null)
    {
        AggregateId = hostId;
        VerifiedBy = verifiedBy;
        Reason = reason;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid VerifiedBy { get; init; }

    /// <summary>Admin-supplied audit reason, carried for the future outbox/audit pipeline.</summary>
    public string? Reason { get; init; }
}

public sealed record HostVerificationRevoked : DomainEvent
{
    public HostVerificationRevoked(
        Guid hostId, Guid verifiedBy, DateTime occurredAtUtc, string? reason = null)
    {
        AggregateId = hostId;
        VerifiedBy = verifiedBy;
        Reason = reason;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid VerifiedBy { get; init; }

    /// <summary>Admin-supplied audit reason, carried for the future outbox/audit pipeline.</summary>
    public string? Reason { get; init; }
}
