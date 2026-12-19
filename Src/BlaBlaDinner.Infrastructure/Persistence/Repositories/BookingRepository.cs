using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using Microsoft.EntityFrameworkCore;
using BookingRoot = BlaBlaDinner.Domain.Booking.BookingAggregate.Booking;

namespace BlaBlaDinner.Infrastructure.Persistence.Repositories;

public class BookingRepository(BlaBlaDinnerDbContext dbContext) : IBookingRepository
{
    private readonly BlaBlaDinnerDbContext _dbContext = dbContext;

    public BookingId NextId() => BookingId.CreateUnique();

    public async Task<BookingRoot?> FindByIdAsync(BookingId bookingId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Bookings
            .SingleOrDefaultAsync(booking => booking.Id == bookingId, cancellationToken);
    }

    public async Task<BookingRoot?> FindActiveByGuestAndDinnerAsync(GuestId guestId, DinnerId dinnerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Bookings
            .SingleOrDefaultAsync(booking =>
                booking.GuestId == guestId
                && booking.DinnerId == dinnerId
                && (booking.Status == BookingStatus.Requested
                    || booking.Status == BookingStatus.PendingHostApproval
                    || booking.Status == BookingStatus.Confirmed),
                cancellationToken);
    }

    public async Task<IReadOnlyList<BookingRoot>> FindActiveByDinnerAsync(DinnerId dinnerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Bookings
            .Where(booking =>
                booking.DinnerId == dinnerId
                && (booking.Status == BookingStatus.Requested
                    || booking.Status == BookingStatus.PendingHostApproval
                    || booking.Status == BookingStatus.Confirmed))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BookingRoot>> FindPendingExpiringBeforeAsync(DateTime expiresBeforeUtc, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Bookings
            .Where(booking =>
                booking.Status == BookingStatus.PendingHostApproval
                && booking.ApprovalDeadline != null
                && booking.ApprovalDeadline.ExpiresAtUtc < expiresBeforeUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BookingRoot>> ListByGuestAsync(GuestId guestId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Bookings
            .AsNoTracking()
            .Where(booking => booking.GuestId == guestId)
            .OrderByDescending(b => b.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BookingRoot>> ListByDinnerAsync(
        DinnerId dinnerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Bookings
            .AsNoTracking()
            .Where(booking => booking.DinnerId == dinnerId)
            .OrderByDescending(booking => booking.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(BookingRoot booking, CancellationToken cancellationToken = default)
    {
        await _dbContext.AddAsync(booking, cancellationToken);
    }

    public Task SaveAsync(BookingRoot booking, int expectedVersion, CancellationToken cancellationToken = default)
    {
        _dbContext.Update(booking);
        _dbContext.Entry(booking).Property(value => value.Version).OriginalValue = expectedVersion;
        return Task.CompletedTask;
    }
}
