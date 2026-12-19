using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate;
using BlaBlaDinner.Domain.Reviews.Shared;
using ErrorOr;
using MediatR;
using DinnerBookingId = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.BookingId;
using DinnerDinnerId = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.DinnerId;
using BookingDinnerId = BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.DinnerId;
using ReviewBookingId = BlaBlaDinner.Domain.Reviews.Shared.BookingId;
using ReviewDinnerId = BlaBlaDinner.Domain.Reviews.Shared.DinnerId;
using ReviewGuestId = BlaBlaDinner.Domain.Reviews.Shared.GuestId;
using ReviewHostId = BlaBlaDinner.Domain.Reviews.Shared.HostId;
using ReviewMenuId = BlaBlaDinner.Domain.Reviews.Shared.MenuId;

namespace BlaBlaDinner.Application.Dinners.Commands.CompleteDinner;

/// <summary>
/// Host-owned completion (P14). Confirmed bookings become COMPLETED and each opens a review
/// opportunity; undecided bookings are rejected so no active booking survives a completed dinner.
/// Everything is written in one unit of work, guarded by optimistic concurrency.
/// </summary>
public class CompleteDinnerCommandHandler(
    IDinnerRepository dinnerRepository,
    IBookingRepository bookingRepository,
    IReviewOpportunityRepository opportunityRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<CompleteDinnerCommand, ErrorOr<Dinner>>
{
    public async Task<ErrorOr<Dinner>> Handle(
        CompleteDinnerCommand request,
        CancellationToken cancellationToken)
    {
        var dinnerId = DinnerDinnerId.Create(request.DinnerId);
        if (dinnerId.IsError) return dinnerId.Errors;

        var dinner = await dinnerRepository.FindByIdAsync(dinnerId.Value, cancellationToken);
        if (dinner is null)
        {
            return Errors.Common.NotFound("Dinner.NotFound", "Dinner was not found.");
        }

        var expectedDinnerVersion = dinner.Version;
        var utcNow = dateTimeProvider.UtcNow;

        var complete = dinner.Complete(utcNow, request.ActorUserId);
        if (complete.IsError) return complete.Errors;

        var activeBookings = await bookingRepository.FindActiveByDinnerAsync(
            BookingDinnerId.Rehydrate(dinner.Id.Value), cancellationToken);

        foreach (var booking in activeBookings)
        {
            var expectedBookingVersion = booking.Version;

            if (booking.Status == BookingStatus.Confirmed)
            {
                var bookingCompleted = booking.Complete(utcNow);
                if (bookingCompleted.IsError) return bookingCompleted.Errors;

                var opportunity = OpenOpportunity(dinner, booking, utcNow);
                if (opportunity.IsError) return opportunity.Errors;

                await opportunityRepository.AddAsync(opportunity.Value, cancellationToken);
            }
            else
            {
                var rejected = booking.Reject(
                    "Dinner completed before a host decision was made.",
                    DecisionBy.System,
                    request.ActorUserId,
                    utcNow);
                if (rejected.IsError) return rejected.Errors;

                dinner.ReleaseSeats(DinnerBookingId.Rehydrate(booking.Id.Value), utcNow);
            }

            await bookingRepository.SaveAsync(booking, expectedBookingVersion, cancellationToken);
        }

        await dinnerRepository.SaveAsync(dinner, expectedDinnerVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return dinner;
    }

    private static ErrorOr<ReviewOpportunity> OpenOpportunity(
        Dinner dinner,
        Domain.Booking.BookingAggregate.Booking booking,
        DateTime utcNow)
    {
        var bookingId = ReviewBookingId.Create(booking.Id.Value);
        if (bookingId.IsError) return bookingId.Errors;
        var reviewDinnerId = ReviewDinnerId.Create(dinner.Id.Value);
        if (reviewDinnerId.IsError) return reviewDinnerId.Errors;
        var hostId = ReviewHostId.Create(booking.HostId.Value);
        if (hostId.IsError) return hostId.Errors;
        var guestId = ReviewGuestId.Create(booking.GuestId.Value);
        if (guestId.IsError) return guestId.Errors;
        var menuId = ReviewMenuId.Create(booking.MenuId.Value);
        if (menuId.IsError) return menuId.Errors;

        // A booking that reaches COMPLETED was honoured, so the host may also review the guest.
        return ReviewOpportunity.Open(
            bookingId.Value,
            reviewDinnerId.Value,
            hostId.Value,
            guestId.Value,
            menuId.Value,
            attended: true,
            completedAtUtc: utcNow,
            utcNow);
    }
}
