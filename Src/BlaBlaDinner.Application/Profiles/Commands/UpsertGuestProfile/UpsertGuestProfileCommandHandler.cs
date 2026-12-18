using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Application.Profiles.Common;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Profiles.Commands.UpsertGuestProfile;

public class UpsertGuestProfileCommandHandler(
    IGuestProfileRepository profileRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<UpsertGuestProfileCommand, ErrorOr<GuestProfile>>
{
    private readonly IGuestProfileRepository _profileRepository = profileRepository;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider = dateTimeProvider;

    public async Task<ErrorOr<GuestProfile>> Handle(
        UpsertGuestProfileCommand command,
        CancellationToken cancellationToken)
    {
        var guestId = GuestId.Create(command.UserId.Value);
        if (guestId.IsError)
        {
            return guestId.Errors;
        }

        var displayName = DisplayName.Create(command.DisplayName);
        if (displayName.IsError)
        {
            return displayName.Errors;
        }

        var bio = ProfileFieldParser.Bio(command.Bio);
        if (bio.IsError)
        {
            return bio.Errors;
        }

        var homeBase = ProfileFieldParser.HomeBase(command.HomeBase);
        if (homeBase.IsError)
        {
            return homeBase.Errors;
        }

        var dietaryPreferences = ProfileFieldParser.DietaryPreferences(command.DietaryPreferences);
        if (dietaryPreferences.IsError)
        {
            return dietaryPreferences.Errors;
        }

        var allergies = ProfileFieldParser.Allergens(command.Allergies);
        if (allergies.IsError)
        {
            return allergies.Errors;
        }

        var now = _dateTimeProvider.UtcNow;
        var profile = await _profileRepository.FindByIdAsync(guestId.Value, cancellationToken);
        var isNew = profile is null;

        if (profile is null)
        {
            var created = GuestProfile.Create(
                guestId.Value,
                command.UserId.Value,
                displayName.Value,
                now);
            if (created.IsError)
            {
                return created.Errors;
            }

            profile = created.Value;
        }

        var expectedVersion = profile.Version;
        var updated = profile.Update(
            displayName.Value,
            bio.Value,
            PhotoUrl.Create(null),
            homeBase.Value,
            dietaryPreferences.Value,
            allergies.Value,
            command.UserId.Value,
            now);
        if (updated.IsError)
        {
            return updated.Errors;
        }

        if (isNew)
        {
            await _profileRepository.AddAsync(profile, cancellationToken);
        }
        else
        {
            await _profileRepository.SaveAsync(profile, expectedVersion, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return profile;
    }
}
