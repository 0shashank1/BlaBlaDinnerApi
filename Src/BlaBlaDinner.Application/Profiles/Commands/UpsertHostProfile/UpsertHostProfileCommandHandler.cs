using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Application.Profiles.Common;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Profiles.Commands.UpsertHostProfile;

public class UpsertHostProfileCommandHandler(
    IHostProfileRepository profileRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<UpsertHostProfileCommand, ErrorOr<HostProfile>>
{
    private readonly IHostProfileRepository _profileRepository = profileRepository;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider = dateTimeProvider;

    public async Task<ErrorOr<HostProfile>> Handle(
        UpsertHostProfileCommand command,
        CancellationToken cancellationToken)
    {
        var hostId = HostId.Create(command.UserId.Value);
        if (hostId.IsError)
        {
            return hostId.Errors;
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

        var languages = ProfileFieldParser.Languages(command.Languages);
        if (languages.IsError)
        {
            return languages.Errors;
        }

        var cuisines = ProfileFieldParser.Cuisines(command.Cuisines);
        if (cuisines.IsError)
        {
            return cuisines.Errors;
        }

        var now = _dateTimeProvider.UtcNow;
        var profile = await _profileRepository.FindByIdAsync(hostId.Value, cancellationToken);
        var isNew = profile is null;

        if (profile is null)
        {
            var created = HostProfile.Create(
                hostId.Value,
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
            languages.Value,
            cuisines.Value,
            homeBase.Value,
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
