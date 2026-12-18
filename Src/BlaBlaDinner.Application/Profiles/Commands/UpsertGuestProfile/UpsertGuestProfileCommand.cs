using BlaBlaDinner.Application.Profiles.Common;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Profiles.Commands.UpsertGuestProfile;

/// <summary>Creates or replaces the caller's guest profile.</summary>
public record UpsertGuestProfileCommand(
    UserId UserId,
    string DisplayName,
    string? Bio,
    IReadOnlyList<string>? DietaryPreferences,
    IReadOnlyList<string>? Allergies,
    HomeBaseCommand? HomeBase) : IRequest<ErrorOr<GuestProfile>>;
