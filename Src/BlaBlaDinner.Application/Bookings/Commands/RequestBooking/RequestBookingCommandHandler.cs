using BlaBlaDinner.Application.Bookings.Common;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Booking.BookingAggregate;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Entities;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using ReservationRejectionReason = BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums.ReservationRejectionReason;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Services;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.Errors;
using ErrorOr;
using MediatR;
using DinnerIdVo = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.DinnerId;
using BookingDinnerId = BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.DinnerId;
using BookingGuestId = BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.GuestId;
using DinnerGuestId = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.GuestId;
using DinnerBookingId = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.BookingId;

namespace BlaBlaDinner.Application.Bookings.Commands.RequestBooking;

public class RequestBookingCommandHandler(
    IBookingRepository bookingRepository,
    IDinnerRepository dinnerRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<RequestBookingCommand, ErrorOr<Booking>>
{
    private static readonly PricingConfiguration PricingConfig = new(0.10m, 0.05m);

    public async Task<ErrorOr<Booking>> Handle(RequestBookingCommand request, CancellationToken cancellationToken)
    {
        var dinnerId = DinnerIdVo.Create(request.DinnerId);
        if (dinnerId.IsError) return dinnerId.Errors;
        var dinner = await dinnerRepository.FindByIdAsync(dinnerId.Value, cancellationToken);
        if (dinner is null) return Errors.Common.NotFound("Dinner.NotFound", "Dinner was not found.");
        var expectedDinnerVersion = dinner.Version;

        var guestId = BookingGuestId.Create(request.ActorUserId);
        if (guestId.IsError) return guestId.Errors;
        var slotCount = SlotCount.Create(request.Slots);
        if (slotCount.IsError) return slotCount.Errors;

        var active = await bookingRepository.FindActiveByGuestAndDinnerAsync(guestId.Value, BookingDinnerId.Rehydrate(dinner.Id.Value), cancellationToken);
        if (active is not null) return Errors.Booking.AlreadyRequested;

        var offer = BookingHelpers.ToOffer(dinner);
        if (offer.IsError) return offer.Errors;

        if (offer.Value.PricingVersion != request.QuotedPricingVersion)
            return Errors.Booking.PriceChanged;

        var quote = PricingService.Quote(offer.Value, request.Slots, PricingConfig, dateTimeProvider.UtcNow);
        if (quote.IsError) return quote.Errors;

        var priceBasis = PriceBasis.Create(offer.Value.PricePerSlot, offer.Value.PricingVersion, PricingConfig.PlatformFeeRate, PricingConfig.TaxRate);
        if (priceBasis.IsError) return priceBasis.Errors;

        var bill = Bill.Create(
            BillId.CreateUnique(),
            offer.Value.PricePerSlot.Currency,
            priceBasis.Value,
            quote.Value.Breakdown.Lines,
            quote.Value.Breakdown.Subtotal,
            quote.Value.Breakdown.PlatformFee,
            quote.Value.Breakdown.Tax,
            dateTimeProvider.UtcNow);
        if (bill.IsError) return bill.Errors;

        GuestNote? note = null;
        if (!string.IsNullOrWhiteSpace(request.GuestNote))
        {
            var noteResult = GuestNote.Create(request.GuestNote);
            if (noteResult.IsError) return noteResult.Errors;
            note = noteResult.Value;
        }

        var attendeeValues = new List<Attendee>();
        foreach (var a in request.Attendees ?? [])
        {
            var attendee = Attendee.Create(AttendeeId.CreateUnique(), a.DisplayName, a.DietaryNote, a.IsPrimary);
            if (attendee.IsError) return attendee.Errors;
            attendeeValues.Add(attendee.Value);
        }

        var booking = Booking.Request(
            bookingRepository.NextId(),
            offer.Value,
            guestId.Value,
            slotCount.Value,
            attendeeValues,
            note,
            bill.Value,
            dateTimeProvider.UtcNow);
        if (booking.IsError) return booking.Errors;

        // Reserve seats in Dinner (inventory source of truth).
        var reserve = dinner.ReserveSeats(
            DinnerBookingId.Rehydrate(booking.Value.Id.Value),
            DinnerGuestId.Rehydrate(request.ActorUserId),
            request.Slots,
            request.QuotedPricingVersion,
            dateTimeProvider.UtcNow);

        if (reserve is not null)
        {
            return reserve.Value switch
            {
                ReservationRejectionReason.BookingClosed => Errors.Booking.BookingClosed,
                ReservationRejectionReason.SoldOut => Errors.Booking.SoldOut,
                ReservationRejectionReason.PriceChanged => Errors.Booking.PriceChanged,
                ReservationRejectionReason.DinnerNotAvailable => Errors.Booking.DinnerNotBookable,
                _ => Errors.Booking.DinnerNotBookable
            };
        }

        // Confirm/await based on booking mode.
        if (booking.Value.BookingMode == BookingMode.Instant)
        {
            var confirm = booking.Value.Confirm(DecisionBy.System, request.ActorUserId, dateTimeProvider.UtcNow);
            if (confirm.IsError) return confirm.Errors;
        }
        else
        {
            if (dinner.BookingPolicy is null)
            {
                return Errors.Booking.DinnerNotBookable;
            }

            var expiresAt = dateTimeProvider.UtcNow.AddHours(dinner.BookingPolicy.ApprovalTimeoutHours);
            var deadline = ApprovalDeadline.Create(expiresAt, dateTimeProvider.UtcNow);
            if (deadline.IsError) return deadline.Errors;
            var awaitApproval = booking.Value.AwaitHostApproval(deadline.Value, dateTimeProvider.UtcNow);
            if (awaitApproval.IsError) return awaitApproval.Errors;
        }

        await bookingRepository.AddAsync(booking.Value, cancellationToken);
        await dinnerRepository.SaveAsync(dinner, expectedDinnerVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return booking.Value;
    }
}
