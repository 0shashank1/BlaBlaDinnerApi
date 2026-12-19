using BlaBlaDinner.Application.Dinners.Commands.DraftDinner;
using BlaBlaDinner.Contracts.Dinners;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using Mapster;

namespace BlaBlaDinner.Api.Common.Mapping;

public class DinnerMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<DraftDinnerRequest, DraftDinnerCommand>()
            .Map(dest => dest.ActorUserId, _ => Guid.Empty)
            .Map(dest => dest.MenuId, src => src.MenuId)
            .Map(dest => dest.Title, src => src.Title)
            .Map(dest => dest.Description, src => src.Description)
            .Map(dest => dest.Schedule, src => src.Schedule == null ? null :
                new DraftDinnerScheduleCommand(src.Schedule.StartAtUtc, src.Schedule.EndAtUtc, src.Schedule.TimeZone, src.Schedule.BookingClosesAtUtc))
            .Map(dest => dest.Capacity, src => src.Capacity == null ? null :
                new DraftDinnerCapacityCommand(src.Capacity.TotalSlots, src.Capacity.MinSlotsPerBooking, src.Capacity.MaxSlotsPerBooking))
            .Map(dest => dest.PricePerSlot, src => src.PricePerSlot == null ? null :
                new DraftDinnerMoneyCommand(src.PricePerSlot.Amount, src.PricePerSlot.Currency))
            .Map(dest => dest.BookingPolicy, src => src.BookingPolicy == null ? null :
                new DraftDinnerBookingPolicyCommand(src.BookingPolicy.Mode, src.BookingPolicy.ApprovalTimeoutHours))
            .Map(dest => dest.CancellationPolicy, src => src.CancellationPolicy == null ? null :
                new DraftDinnerCancellationPolicyCommand(src.CancellationPolicy.Type, src.CancellationPolicy.FreeCancellationHoursBeforeStart));

        config.NewConfig<Dinner, DinnerResponse>()
            .Map(dest => dest.Id, src => src.Id.Value.ToString())
            .Map(dest => dest.HostId, src => src.HostId.Value.ToString())
            .Map(dest => dest.MenuId, src => src.MenuRef.MenuId.ToString())
            .Map(dest => dest.Title, src => src.Title.Value)
            .Map(dest => dest.Description, src => src.Description.Value)
            .Map(dest => dest.Status, src => src.Status.Name)
            .Map(dest => dest.Schedule, src => src.Schedule)
            .Map(dest => dest.Venue, src => src.Venue)
            .Map(dest => dest.Capacity, src => src.Capacity)
            .Map(dest => dest.PricePerSlot, src => src.Pricing == null ? null : src.Pricing.PricePerSlot)
            .Map(dest => dest.PricingVersion, src => src.Pricing == null ? (int?)null : src.Pricing.PricingVersion)
            .Map(dest => dest.BookingPolicy, src => src.BookingPolicy)
            .Map(dest => dest.CancellationPolicy, src => src.CancellationPolicy)
            .Map(dest => dest.HouseRules, src => src.HouseRules)
            .Map(dest => dest.DietaryTags, src => src.DietaryTags.Select(t => t.Name).ToList())
            .Map(dest => dest.CuisineTags, src => src.CuisineTags.Select(t => t.Value).ToList())
            .Map(dest => dest.ReservedSlots, src => src.ReservedSlots)
            .Map(dest => dest.AvailableSlots, src => src.AvailableSlots)
            .Map(dest => dest.Version, src => src.Version)
            .Map(dest => dest.CreatedAtUtc, src => src.CreatedAtUtc)
            .Map(dest => dest.PublishedAtUtc, src => src.PublishedAtUtc)
            .Map(dest => dest.UpdatedAtUtc, src => src.UpdatedAtUtc);

        config.NewConfig<DinnerSchedule, DinnerScheduleResponse>()
            .Map(dest => dest.StartAtUtc, src => src.StartAtUtc)
            .Map(dest => dest.EndAtUtc, src => src.EndAtUtc)
            .Map(dest => dest.TimeZone, src => src.TimeZone)
            .Map(dest => dest.BookingClosesAtUtc, src => src.BookingClosesAtUtc);

        config.NewConfig<Venue, DinnerVenueResponse>()
            .Map(dest => dest.Address, src => src.Address)
            .Map(dest => dest.GeoPoint, src => src.Location)
            .Map(dest => dest.PublicArea, src => src.PublicArea)
            .Map(dest => dest.AccessNotes, src => src.AccessNotes);

        config.NewConfig<BlaBlaDinner.Domain.Common.ValueObjects.Address, AddressResponse>()
            .Map(dest => dest.Line1, src => src.Line1)
            .Map(dest => dest.Line2, src => src.Line2)
            .Map(dest => dest.Locality, src => src.Locality)
            .Map(dest => dest.City, src => src.City)
            .Map(dest => dest.Region, src => src.Region)
            .Map(dest => dest.PostalCode, src => src.PostalCode)
            .Map(dest => dest.CountryCode, src => src.CountryCode);

        config.NewConfig<BlaBlaDinner.Domain.Common.ValueObjects.GeoPoint, GeoPointResponse>()
            .Map(dest => dest.Latitude, src => src.Latitude)
            .Map(dest => dest.Longitude, src => src.Longitude);

        config.NewConfig<PublicArea, PublicAreaResponse>()
            .Map(dest => dest.Locality, src => src.Locality)
            .Map(dest => dest.ApproximatePoint, src => src.ApproximatePoint)
            .Map(dest => dest.RadiusMeters, src => src.RadiusMeters);

        config.NewConfig<Capacity, DinnerCapacityResponse>()
            .Map(dest => dest.TotalSlots, src => src.TotalSlots)
            .Map(dest => dest.MinSlotsPerBooking, src => src.MinSlotsPerBooking)
            .Map(dest => dest.MaxSlotsPerBooking, src => src.MaxSlotsPerBooking);

        config.NewConfig<BlaBlaDinner.Domain.Common.ValueObjects.Money, MoneyResponse>()
            .Map(dest => dest.Amount, src => src.Amount)
            .Map(dest => dest.Currency, src => src.Currency);

        config.NewConfig<BookingPolicy, DinnerBookingPolicyResponse>()
            .Map(dest => dest.Mode, src => src.Mode.Name)
            .Map(dest => dest.ApprovalTimeoutHours, src => src.ApprovalTimeoutHours);

        config.NewConfig<CancellationPolicy, DinnerCancellationPolicyResponse>()
            .Map(dest => dest.Type, src => src.Type.Name)
            .Map(dest => dest.FreeCancellationHoursBeforeStart, src => src.FreeCancellationHoursBeforeStart);

        config.NewConfig<Dinner, HostDinnerSummaryResponse>()
            .Map(dest => dest.Id, src => src.Id.Value.ToString())
            .Map(dest => dest.Title, src => src.Title.Value)
            .Map(dest => dest.Status, src => src.Status.Name)
            .Map(dest => dest.StartAtUtc, src => src.Schedule == null ? (DateTime?)null : src.Schedule.StartAtUtc)
            .Map(dest => dest.TotalSlots, src => src.Capacity == null ? (int?)null : src.Capacity.TotalSlots)
            .Map(dest => dest.ReservedSlots, src => src.ReservedSlots)
            .Map(dest => dest.AvailableSlots, src => src.AvailableSlots)
            .Map(dest => dest.PricingVersion, src => src.Pricing == null ? (int?)null : src.Pricing.PricingVersion)
            .Map(dest => dest.Version, src => src.Version);
    }
}
