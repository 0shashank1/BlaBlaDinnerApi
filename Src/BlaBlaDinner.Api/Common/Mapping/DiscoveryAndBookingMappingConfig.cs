using BlaBlaDinner.Application.Bookings.Queries.GetBookingQuote;
using BlaBlaDinner.Application.Discovery.Queries.SearchDinners;
using BlaBlaDinner.Contracts.Bookings;
using BlaBlaDinner.Contracts.Discovery;
using BlaBlaDinner.Domain.Booking.BookingAggregate;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Entities;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Services;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using Mapster;
using DinnerAggregate = BlaBlaDinner.Domain.Dinner.DinnerAggregate.Dinner;
using DinnerContracts = BlaBlaDinner.Contracts.Dinners;

namespace BlaBlaDinner.Api.Common.Mapping;

public class DiscoveryAndBookingMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<SearchDinnersResult, SearchDinnersResponse>()
            .Map(dest => dest.Query, src => new SearchDinnersQueryResponse(
                new DinnerContracts.GeoPointResponse(src.Lat ?? 0, src.Lng ?? 0),
                src.RadiusKm,
                src.RequiredSlots,
                src.Sort))
            .Map(dest => dest.Results, src => src.Items)
            .Map(dest => dest.Page, src => new PageResponse(src.NextCursor, src.Limit));

        config.NewConfig<DinnerSearchItem, DinnerSearchResultResponse>()
            .Map(dest => dest.DinnerId, src => src.Dinner.Id.Value.ToString())
            .Map(dest => dest.Title, src => src.Dinner.Title.Value)
            .Map(dest => dest.DistanceMeters, src => src.DistanceMeters)
            .Map(dest => dest.PublicArea, src => src.Dinner.Venue!.PublicArea)
            .Map(dest => dest.StartAtUtc, src => src.Dinner.Schedule!.StartAtUtc)
            .Map(dest => dest.TimeZone, src => src.Dinner.Schedule!.TimeZone)
            .Map(dest => dest.PricePerSlot, src => src.Dinner.Pricing!.PricePerSlot)
            .Map(dest => dest.AvailableSlots, src => src.Dinner.AvailableSlots)
            .Map(dest => dest.BookingMode, src => src.Dinner.BookingPolicy.Mode.Name)
            .Map(dest => dest.CuisineTags, src => src.Dinner.CuisineTags.Select(t => t.Value).ToList())
            .Map(dest => dest.DietaryTags, src => src.Dinner.DietaryTags.Select(t => t.Name).ToList());

        config.NewConfig<DinnerAggregate, DinnerDetailsResponse>()
            .Map(dest => dest.DinnerId, src => src.Id.Value.ToString())
            .Map(dest => dest.HostId, src => src.HostId.Value.ToString())
            .Map(dest => dest.MenuId, src => src.MenuRef.MenuId.ToString())
            .Map(dest => dest.Title, src => src.Title.Value)
            .Map(dest => dest.Description, src => src.Description.Value)
            .Map(dest => dest.Status, src => src.Status.Name)
            .Map(dest => dest.StartAtUtc, src => src.Schedule == null ? (DateTime?)null : src.Schedule.StartAtUtc)
            .Map(dest => dest.EndAtUtc, src => src.Schedule == null ? (DateTime?)null : src.Schedule.EndAtUtc)
            .Map(dest => dest.TimeZone, src => src.Schedule == null ? null : src.Schedule.TimeZone)
            .Map(dest => dest.BookingClosesAtUtc, src => src.Schedule == null ? (DateTime?)null : src.Schedule.BookingClosesAtUtc)
            .Map(dest => dest.PublicArea, src => src.Venue == null ? null : src.Venue.PublicArea)
            .Map(dest => dest.Capacity, src => src.Capacity)
            .Map(dest => dest.AvailableSlots, src => src.AvailableSlots)
            .Map(dest => dest.PricePerSlot, src => src.Pricing == null ? null : src.Pricing.PricePerSlot)
            .Map(dest => dest.PricingVersion, src => src.Pricing == null ? (int?)null : src.Pricing.PricingVersion)
            .Map(dest => dest.BookingMode, src => src.BookingPolicy.Mode.Name)
            .Map(dest => dest.CancellationPolicy, src => src.CancellationPolicy)
            .Map(dest => dest.DietaryTags, src => src.DietaryTags.Select(t => t.Name).ToList())
            .Map(dest => dest.CuisineTags, src => src.CuisineTags.Select(t => t.Value).ToList());

        // Quote
        config.NewConfig<GetBookingQuoteResult, QuoteResponse>()
            .ConstructUsing(src => new QuoteResponse(
                src.DinnerId.ToString(),
                src.Slots,
                new MoneyResponse(src.Quote.Breakdown.Lines.First(l => l.Code == BlaBlaDinner.Domain.Booking.BookingAggregate.Enums.BillLineCode.Seat).UnitAmount ?? 0, src.Quote.Breakdown.Total.Currency),
                src.PricingVersion,
                src.Quote.AvailableSlots,
                new PriceBreakdownResponse(
                    new MoneyResponse(src.Quote.Breakdown.Subtotal.Amount, src.Quote.Breakdown.Subtotal.Currency),
                    new MoneyResponse(src.Quote.Breakdown.PlatformFee.Amount, src.Quote.Breakdown.PlatformFee.Currency),
                    new MoneyResponse(src.Quote.Breakdown.Tax.Amount, src.Quote.Breakdown.Tax.Currency),
                    new MoneyResponse(src.Quote.Breakdown.Total.Amount, src.Quote.Breakdown.Total.Currency),
                    src.Quote.Breakdown.Lines.Select(l => new BillLineResponse(l.Code.Name, l.Description, l.Quantity, l.UnitAmount, l.Rate, l.Amount)).ToList()),
                src.Quote.ValidUntilUtc));

        // Booking
        config.NewConfig<Booking, BookingResponse>()
            .ConstructUsing(src => new BookingResponse(
                src.Id.Value.ToString(),
                src.DinnerId.Value.ToString(),
                src.HostId.Value.ToString(),
                src.GuestId.Value.ToString(),
                src.MenuId.Value.ToString(),
                src.Status.Name,
                src.Slots.Value,
                src.Attendees.Select(a => new AttendeeResponse(a.Id.Value.ToString(), a.DisplayName, a.DietaryNote, a.IsPrimary)).ToList(),
                src.GuestNote == null ? null : src.GuestNote.Value,
                new DinnerTimingResponse(src.DinnerTiming.StartAtUtc, src.DinnerTiming.TimeZone),
                new CancellationPolicyResponse(src.CancellationPolicy.Type.Name, src.CancellationPolicy.FreeCancellationHoursBeforeStart),
                src.BookingMode.Name,
                src.ApprovalDeadline == null ? null : new ApprovalDeadlineResponse(src.ApprovalDeadline.ExpiresAtUtc),
                new BillResponse(
                    src.Bill.Id.Value.ToString(),
                    src.Bill.Currency,
                    new PriceBasisResponse(src.Bill.PriceBasis.PricePerSlot.Amount, src.Bill.PriceBasis.PricePerSlot.Currency, src.Bill.PriceBasis.PricingVersion, src.Bill.PriceBasis.PlatformFeeRate, src.Bill.PriceBasis.TaxRate),
                    src.Bill.Lines.Select(l => new BillLineResponse(l.Code.Name, l.Description, l.Quantity, l.UnitAmount, l.Rate, l.Amount)).ToList(),
                    new MoneyResponse(src.Bill.Subtotal.Amount, src.Bill.Subtotal.Currency),
                    new MoneyResponse(src.Bill.PlatformFee.Amount, src.Bill.PlatformFee.Currency),
                    new MoneyResponse(src.Bill.Tax.Amount, src.Bill.Tax.Currency),
                    new MoneyResponse(src.Bill.Total.Amount, src.Bill.Total.Currency),
                    src.Bill.PaymentMode.Name,
                    src.Bill.CalculatedAtUtc),
                src.Decision == null ? null : new DecisionResponse(src.Decision.DecidedAtUtc, src.Decision.DecidedBy.Name, src.Decision.Reason),
                src.Cancellation == null ? null : new CancellationResponse(src.Cancellation.CancelledAtUtc, src.Cancellation.CancelledBy.Name, src.Cancellation.Reason, src.Cancellation.Late),
                src.Version,
                src.CreatedAtUtc,
                src.UpdatedAtUtc));

        config.NewConfig<Booking, BookingSummaryResponse>()
            .ConstructUsing(src => new BookingSummaryResponse(
                src.Id.Value.ToString(),
                src.DinnerId.Value.ToString(),
                src.Status.Name,
                src.Slots.Value,
                src.DinnerTiming.StartAtUtc,
                new MoneyResponse(src.Bill.Total.Amount, src.Bill.Total.Currency),
                src.Version,
                src.CreatedAtUtc));
    }
}
