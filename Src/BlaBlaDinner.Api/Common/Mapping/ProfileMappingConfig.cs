using BlaBlaDinner.Application.Profiles.Commands.UpsertGuestProfile;
using BlaBlaDinner.Application.Profiles.Commands.UpsertHostProfile;
using BlaBlaDinner.Application.Profiles.Common;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using Mapster;
using ProfileContracts = BlaBlaDinner.Contracts.Profiles;

namespace BlaBlaDinner.Api.Common.Mapping;

public class ProfileMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<(ProfileContracts.GuestProfileRequest Request, UserId UserId), UpsertGuestProfileCommand>()
            .Map(dest => dest.UserId, src => src.UserId)
            .Map(dest => dest.DisplayName, src => src.Request.DisplayName)
            .Map(dest => dest.Bio, src => src.Request.Bio)
            .Map(dest => dest.DietaryPreferences, src => src.Request.DietaryPreferences)
            .Map(dest => dest.Allergies, src => src.Request.Allergies)
            .Map(dest => dest.HomeBase, src => src.Request.HomeBase == null
                ? null
                : new HomeBaseCommand(
                    src.Request.HomeBase.City,
                    src.Request.HomeBase.Region,
                    src.Request.HomeBase.CountryCode));

        config.NewConfig<(ProfileContracts.HostProfileRequest Request, UserId UserId), UpsertHostProfileCommand>()
            .Map(dest => dest.UserId, src => src.UserId)
            .Map(dest => dest.DisplayName, src => src.Request.DisplayName)
            .Map(dest => dest.Bio, src => src.Request.Bio)
            .Map(dest => dest.Languages, src => src.Request.Languages)
            .Map(dest => dest.Cuisines, src => src.Request.Cuisines)
            .Map(dest => dest.HomeBase, src => src.Request.HomeBase == null
                ? null
                : new HomeBaseCommand(
                    src.Request.HomeBase.City,
                    src.Request.HomeBase.Region,
                    src.Request.HomeBase.CountryCode));

        config.NewConfig<HomeBase, ProfileContracts.HomeBaseResponse>()
            .Map(dest => dest.City, src => src.City)
            .Map(dest => dest.Region, src => src.Region)
            .Map(dest => dest.CountryCode, src => src.CountryCode);

        config.NewConfig<ReliabilityStats, ProfileContracts.ReliabilityStatsResponse>()
            .Map(dest => dest.CompletedBookings, src => src.CompletedBookings)
            .Map(dest => dest.LateCancellations, src => src.LateCancellations)
            .Map(dest => dest.NoShows, src => src.NoShows);

        config.NewConfig<RatingSnapshot, ProfileContracts.RatingResponse>()
            .Map(dest => dest.Average, src => src.Average)
            .Map(dest => dest.Count, src => src.Count);

        config.NewConfig<GuestProfile, ProfileContracts.GuestProfileResponse>()
            .Map(dest => dest.GuestId, src => src.Id.Value)
            .Map(dest => dest.DisplayName, src => src.DisplayName.Value)
            .Map(dest => dest.Bio, src => src.Bio.Value)
            .Map(dest => dest.DietaryPreferences, src => src.DietaryPreferences.Select(tag => tag.Name).ToList())
            .Map(dest => dest.Allergies, src => src.Allergies.Select(allergen => allergen.Name).ToList())
            .Map(dest => dest.HomeBase, src => src.HomeBase)
            .Map(dest => dest.ReliabilityStats, src => src.Reliability)
            .Map(dest => dest.Rating, src => src.RatingSnapshot);

        config.NewConfig<HostProfile, ProfileContracts.HostProfileResponse>()
            .Map(dest => dest.HostId, src => src.Id.Value)
            .Map(dest => dest.DisplayName, src => src.DisplayName.Value)
            .Map(dest => dest.Bio, src => src.Bio.Value)
            .Map(dest => dest.Languages, src => src.Languages.Select(language => language.Value).ToList())
            .Map(dest => dest.Cuisines, src => src.CuisineSpecialties.Select(cuisine => cuisine.Value).ToList())
            .Map(dest => dest.HomeBase, src => src.HomeBase)
            .Map(dest => dest.VerificationStatus, src => src.Verification.Status.Name)
            .Map(dest => dest.Rating, src => src.RatingSnapshot);
    }
}
