using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BookingRoot = BlaBlaDinner.Domain.Booking.BookingAggregate.Booking;

namespace BlaBlaDinner.Application.Common.Interfaces.Persistence;

/// <summary>
/// Persistence port for the Booking aggregate. Implementations live in infrastructure.
/// Save uses the optimistic-concurrency token (I-BKG-6).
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

    Task<IReadOnlyList<BookingRoot>> ListByGuestAsync(GuestId guestId, CancellationToken cancellationToken = default);

    /// <summary>Host-scoped query: every booking that belongs to one dinner.</summary>
    Task<IReadOnlyList<BookingRoot>> ListByDinnerAsync(DinnerId dinnerId, CancellationToken cancellationToken = default);

    Task AddAsync(BookingRoot booking, CancellationToken cancellationToken = default);

    Task SaveAsync(BookingRoot booking, int expectedVersion, CancellationToken cancellationToken = default);
}
