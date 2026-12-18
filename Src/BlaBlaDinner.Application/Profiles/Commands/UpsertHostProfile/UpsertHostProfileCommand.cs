using BlaBlaDinner.Application.Profiles.Common;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Profiles.Commands.UpsertHostProfile;

/// <summary>Creates or replaces the caller's host profile.</summary>
public record UpsertHostProfileCommand(
    UserId UserId,
    string DisplayName,
    string? Bio,
    IReadOnlyList<string>? Languages,
    IReadOnlyList<string>? Cuisines,
    HomeBaseCommand? HomeBase) : IRequest<ErrorOr<HostProfile>>;
