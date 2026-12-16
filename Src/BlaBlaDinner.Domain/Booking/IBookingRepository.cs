using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BookingRoot = BlaBlaDinner.Domain.Booking.BookingAggregate.Booking;

namespace BlaBlaDinner.Domain.Booking;

/// <summary>
/// Persistence port for the Booking aggregate. Declared in the domain layer; implementations live
/// in infrastructure. Save uses the optimistic-concurrency token (I-BKG-6).
/// </summary>
public interface IBookingRepository
{
    BookingId NextId();

    Task<BookingRoot?> FindByIdAsync(BookingId bookingId, CancellationToken cancellationToken = default);

    Task<BookingRoot?> FindActiveByGuestAndDinnerAsync(
        GuestId guestId, DinnerId dinnerId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingRoot>> FindActiveByDinnerAsync(
        DinnerId dinnerId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingRoot>> FindPendingExpiringBeforeAsync(
        DateTime expiresBeforeUtc, CancellationToken cancellationToken = default);

    Task SaveAsync(BookingRoot booking, int expectedVersion, CancellationToken cancellationToken = default);
}
