namespace BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Events;

public sealed record UserRegistered : DomainEvent
{
    public UserRegistered(Guid userId, string email, IReadOnlyList<string> roles, DateTime occurredAtUtc)
    {
        AggregateId = userId;
        Email = email;
        Roles = roles;
        OccurredAtUtc = occurredAtUtc;
    }

    public string Email { get; init; }
    public IReadOnlyList<string> Roles { get; init; }
}

public sealed record UserLoggedIn : DomainEvent
{
    public UserLoggedIn(Guid userId, DateTime occurredAtUtc)
    {
        AggregateId = userId;
        OccurredAtUtc = occurredAtUtc;
    }
}

public sealed record LoginFailed : DomainEvent
{
    public LoginFailed(Guid userId, int attempts, DateTime? lockedUntil, DateTime occurredAtUtc)
    {
        AggregateId = userId;
        Attempts = attempts;
        LockedUntil = lockedUntil;
        OccurredAtUtc = occurredAtUtc;
    }

    public int Attempts { get; init; }
    public DateTime? LockedUntil { get; init; }
}

public sealed record UserLockedOut : DomainEvent
{
    public UserLockedOut(Guid userId, DateTime lockedUntil, DateTime occurredAtUtc)
    {
        AggregateId = userId;
        LockedUntil = lockedUntil;
        OccurredAtUtc = occurredAtUtc;
    }

    public DateTime LockedUntil { get; init; }
}

public sealed record HostRoleGranted : DomainEvent
{
    public HostRoleGranted(Guid userId, DateTime occurredAtUtc)
    {
        AggregateId = userId;
        OccurredAtUtc = occurredAtUtc;
    }
}

public sealed record AdminRoleGranted : DomainEvent
{
    public AdminRoleGranted(Guid userId, Guid grantedByUserId, DateTime occurredAtUtc, string? reason = null)
    {
        AggregateId = userId;
        GrantedByUserId = grantedByUserId;
        Reason = reason;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid GrantedByUserId { get; init; }

    /// <summary>Operator-supplied audit reason.</summary>
    public string? Reason { get; init; }
}

public sealed record PasswordChanged : DomainEvent
{
    public PasswordChanged(Guid userId, DateTime occurredAtUtc)
    {
        AggregateId = userId;
        OccurredAtUtc = occurredAtUtc;
    }
}

public sealed record SessionStarted : DomainEvent
{
    public SessionStarted(Guid userId, Guid sessionId, string device, DateTime occurredAtUtc)
    {
        AggregateId = userId;
        SessionId = sessionId;
        Device = device;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid SessionId { get; init; }
    public string Device { get; init; }
}

public sealed record SessionRotated : DomainEvent
{
    public SessionRotated(Guid userId, Guid sessionId, DateTime occurredAtUtc)
    {
        AggregateId = userId;
        SessionId = sessionId;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid SessionId { get; init; }
}

public sealed record SessionRevoked : DomainEvent
{
    public SessionRevoked(Guid userId, Guid sessionId, string reason, DateTime occurredAtUtc)
    {
        AggregateId = userId;
        SessionId = sessionId;
        Reason = reason;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid SessionId { get; init; }
    public string Reason { get; init; }
}

public sealed record UserSuspended : DomainEvent
{
    public UserSuspended(Guid userId, string reason, DateTime occurredAtUtc)
    {
        AggregateId = userId;
        Reason = reason;
        OccurredAtUtc = occurredAtUtc;
    }

    public string Reason { get; init; }
}

public sealed record UserReinstated : DomainEvent
{
    public UserReinstated(Guid userId, DateTime occurredAtUtc)
    {
        AggregateId = userId;
        OccurredAtUtc = occurredAtUtc;
    }
}
