using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using BlaBlaDinner.Domain.Menu.MenuAggregate;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate;
using BlaBlaDinner.Domain.Reviews.Shared;
using BookingRoot = BlaBlaDinner.Domain.Booking.BookingAggregate.Booking;
using BookingDinnerId = BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.DinnerId;
using BookingGuestId = BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.GuestId;
using BookingIdVo = BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.BookingId;
using DinnerRoot = BlaBlaDinner.Domain.Dinner.DinnerAggregate.Dinner;
using DinnerHostId = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.HostId;
using DinnerIdVo = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.DinnerId;
using MenuHostId = BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects.HostId;
using ProfileGuestId = BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects.GuestId;
using ProfileHostId = BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects.HostId;

namespace BlaBlaDinner.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Deterministic in-memory replacements for the persistence ports. They let the integration
/// tests exercise the real HTTP pipeline, JWT policy, validation, MediatR handlers and domain
/// transitions without requiring a PostgreSQL container.
/// </summary>
public sealed class InMemoryUserAccountRepository : IUserAccountRepository
{
    private readonly Dictionary<Guid, UserAccount> _accounts = [];
    private readonly Dictionary<Guid, int> _storedVersions = [];

    public IReadOnlyDictionary<Guid, UserAccount> Accounts => _accounts;

    public void Reset()
    {
        _accounts.Clear();
        _storedVersions.Clear();
    }

    public void Seed(UserAccount account)
    {
        _accounts[account.Id.Value] = account;
        _storedVersions[account.Id.Value] = account.Version;
    }

    public UserId NextId() => UserId.CreateUnique();

    public Task<UserAccount?> FindByIdAsync(
        UserId userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_accounts.GetValueOrDefault(userId.Value));

    public Task<UserAccount?> FindByEmailAsync(
        EmailAddress email, CancellationToken cancellationToken = default) =>
        Task.FromResult(_accounts.Values.FirstOrDefault(a => a.Email == email));

    public Task<bool> ExistsByEmailAsync(
        EmailAddress email, CancellationToken cancellationToken = default) =>
        Task.FromResult(_accounts.Values.Any(a => a.Email == email));

    public Task AddAsync(UserAccount account, CancellationToken cancellationToken = default)
    {
        Seed(account);
        return Task.CompletedTask;
    }

    public Task SaveAsync(
        UserAccount account, int expectedVersion, CancellationToken cancellationToken = default)
    {
        if (_storedVersions.TryGetValue(account.Id.Value, out var storedVersion) &&
            storedVersion != expectedVersion)
        {
            throw new InvalidOperationException(
                $"Concurrency conflict on user {account.Id.Value}: expected {expectedVersion}, found {storedVersion}.");
        }

        Seed(account);
        return Task.CompletedTask;
    }
}

public sealed class InMemoryHostProfileRepository : IHostProfileRepository
{
    private readonly Dictionary<Guid, HostProfile> _profiles = [];
    private readonly Dictionary<Guid, int> _storedVersions = [];

    public IReadOnlyDictionary<Guid, HostProfile> Profiles => _profiles;

    public void Reset()
    {
        _profiles.Clear();
        _storedVersions.Clear();
    }

    public void Seed(HostProfile profile)
    {
        _profiles[profile.Id.Value] = profile;
        _storedVersions[profile.Id.Value] = profile.Version;
    }

    public Task<HostProfile?> FindByIdAsync(
        ProfileHostId hostId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_profiles.GetValueOrDefault(hostId.Value));

    public Task AddAsync(HostProfile profile, CancellationToken cancellationToken = default)
    {
        Seed(profile);
        return Task.CompletedTask;
    }

    public Task SaveAsync(
        HostProfile profile, int expectedVersion, CancellationToken cancellationToken = default)
    {
        if (_storedVersions.TryGetValue(profile.Id.Value, out var storedVersion) &&
            storedVersion != expectedVersion)
        {
            throw new InvalidOperationException(
                $"Concurrency conflict on host {profile.Id.Value}: expected {expectedVersion}, found {storedVersion}.");
        }

        Seed(profile);
        return Task.CompletedTask;
    }
}

public sealed class InMemoryReviewRepository : IReviewRepository
{
    private readonly Dictionary<Guid, Review> _reviews = [];
    private readonly Dictionary<Guid, int> _storedVersions = [];

    public IReadOnlyDictionary<Guid, Review> Reviews => _reviews;

    public void Reset()
    {
        _reviews.Clear();
        _storedVersions.Clear();
    }

    public void Seed(Review review)
    {
        _reviews[review.Id.Value] = review;
        _storedVersions[review.Id.Value] = review.Version;
    }

    public Task<Review?> FindByIdAsync(
        ReviewId reviewId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_reviews.GetValueOrDefault(reviewId.Value));

    public Task<bool> ExistsByBookingAndSubjectAsync(
        BookingId bookingId,
        SubjectType subjectType,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_reviews.Values.Any(review =>
            review.BookingId == bookingId && review.Subject.Type == subjectType));

    public Task<IReadOnlyList<Review>> ListBySubjectAsync(
        SubjectRef subject,
        ReviewStatus status,
        int limit,
        DateTime? cursorSubmittedAtUtc,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Review> result = _reviews.Values
            .Where(review => review.Subject == subject && review.Status == status)
            .Where(review => cursorSubmittedAtUtc is null ||
                             review.SubmittedAtUtc < cursorSubmittedAtUtc.Value)
            .OrderByDescending(review => review.SubmittedAtUtc)
            .Take(limit)
            .ToList();
        return Task.FromResult(result);
    }

    public Task AddAsync(Review review, CancellationToken cancellationToken = default)
    {
        Seed(review);
        return Task.CompletedTask;
    }

    public Task SaveAsync(
        Review review, int expectedVersion, CancellationToken cancellationToken = default)
    {
        if (_storedVersions.TryGetValue(review.Id.Value, out var storedVersion) &&
            storedVersion != expectedVersion)
        {
            throw new InvalidOperationException(
                $"Concurrency conflict on review {review.Id.Value}: expected {expectedVersion}, found {storedVersion}.");
        }

        Seed(review);
        return Task.CompletedTask;
    }
}

public sealed class InMemoryRatingSummaryRepository : IRatingSummaryRepository
{
    private readonly Dictionary<string, RatingSummary> _summaries = [];
    private readonly Dictionary<string, int> _storedVersions = [];

    public IReadOnlyDictionary<string, RatingSummary> Summaries => _summaries;

    public void Reset()
    {
        _summaries.Clear();
        _storedVersions.Clear();
    }

    public void Seed(RatingSummary summary)
    {
        _summaries[summary.Id.Value] = summary;
        _storedVersions[summary.Id.Value] = summary.Version;
    }

    public Task<RatingSummary?> FindBySubjectAsync(
        SubjectRef subject, CancellationToken cancellationToken = default) =>
        Task.FromResult(_summaries.GetValueOrDefault(SummaryId.Rehydrate(subject).Value));

    public Task AddAsync(RatingSummary summary, CancellationToken cancellationToken = default)
    {
        Seed(summary);
        return Task.CompletedTask;
    }

    public Task SaveAsync(
        RatingSummary summary, int expectedVersion, CancellationToken cancellationToken = default)
    {
        if (_storedVersions.TryGetValue(summary.Id.Value, out var storedVersion) &&
            storedVersion != expectedVersion)
        {
            throw new InvalidOperationException(
                $"Concurrency conflict on rating summary {summary.Id.Value}: expected {expectedVersion}, found {storedVersion}.");
        }

        Seed(summary);
        return Task.CompletedTask;
    }
}

public sealed class InMemoryGuestProfileRepository : IGuestProfileRepository
{
    private readonly Dictionary<Guid, GuestProfile> _profiles = [];
    private readonly Dictionary<Guid, int> _storedVersions = [];

    public IReadOnlyDictionary<Guid, GuestProfile> Profiles => _profiles;

    public void Reset()
    {
        _profiles.Clear();
        _storedVersions.Clear();
    }

    public void Seed(GuestProfile profile)
    {
        _profiles[profile.Id.Value] = profile;
        _storedVersions[profile.Id.Value] = profile.Version;
    }

    public Task<GuestProfile?> FindByIdAsync(
        ProfileGuestId guestId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_profiles.GetValueOrDefault(guestId.Value));

    public Task AddAsync(GuestProfile profile, CancellationToken cancellationToken = default)
    {
        Seed(profile);
        return Task.CompletedTask;
    }

    public Task SaveAsync(
        GuestProfile profile, int expectedVersion, CancellationToken cancellationToken = default)
    {
        if (_storedVersions.TryGetValue(profile.Id.Value, out var storedVersion) &&
            storedVersion != expectedVersion)
        {
            throw new InvalidOperationException(
                $"Concurrency conflict on guest {profile.Id.Value}: expected {expectedVersion}, found {storedVersion}.");
        }

        Seed(profile);
        return Task.CompletedTask;
    }
}

public sealed class InMemoryMenuRepository : IMenuRepository
{
    private readonly Dictionary<Guid, Menu> _menus = [];
    private readonly Dictionary<Guid, int> _storedVersions = [];

    public IReadOnlyDictionary<Guid, Menu> Menus => _menus;

    public void Reset()
    {
        _menus.Clear();
        _storedVersions.Clear();
    }

    public void Seed(Menu menu)
    {
        _menus[menu.Id.Value] = menu;
        _storedVersions[menu.Id.Value] = menu.Version;
    }

    public BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects.MenuId NextId() =>
        BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects.MenuId.CreateUnique();

    public Task<Menu?> FindByIdAsync(
        BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects.MenuId menuId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_menus.GetValueOrDefault(menuId.Value));

    public Task<IReadOnlyList<Menu>> ListByHostAsync(
        MenuHostId hostId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Menu> result = _menus.Values
            .Where(menu => menu.HostId.Value == hostId.Value)
            .ToList();
        return Task.FromResult(result);
    }

    public Task AddAsync(Menu menu, CancellationToken cancellationToken = default)
    {
        Seed(menu);
        return Task.CompletedTask;
    }

    public Task SaveAsync(
        Menu menu, int expectedVersion, CancellationToken cancellationToken = default)
    {
        if (_storedVersions.TryGetValue(menu.Id.Value, out var storedVersion) &&
            storedVersion != expectedVersion)
        {
            throw new InvalidOperationException(
                $"Concurrency conflict on menu {menu.Id.Value}: expected {expectedVersion}, found {storedVersion}.");
        }

        Seed(menu);
        return Task.CompletedTask;
    }
}

public sealed class InMemoryDinnerRepository : IDinnerRepository
{
    private readonly Dictionary<Guid, DinnerRoot> _dinners = [];
    private readonly Dictionary<Guid, int> _storedVersions = [];

    public IReadOnlyDictionary<Guid, DinnerRoot> Dinners => _dinners;

    public void Reset()
    {
        _dinners.Clear();
        _storedVersions.Clear();
    }

    public void Seed(DinnerRoot dinner)
    {
        _dinners[dinner.Id.Value] = dinner;
        _storedVersions[dinner.Id.Value] = dinner.Version;
    }

    public DinnerIdVo NextId() => DinnerIdVo.CreateUnique();

    public Task<DinnerRoot?> FindByIdAsync(
        DinnerIdVo dinnerId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_dinners.GetValueOrDefault(dinnerId.Value));

    public Task<IReadOnlyList<DinnerRoot>> ListByHostAsync(
        DinnerHostId hostId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<DinnerRoot> result = _dinners.Values
            .Where(dinner => dinner.HostId.Value == hostId.Value)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<DinnerRoot>> ListPublishedAsync(
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<DinnerRoot> result = _dinners.Values
            .Where(dinner => dinner.Status == DinnerStatus.Published ||
                             dinner.Status == DinnerStatus.BookingClosed)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<DinnerRoot>> FindPublishedEndingBeforeAsync(
        DateTime endBeforeUtc, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<DinnerRoot> result = _dinners.Values
            .Where(dinner => dinner.Status == DinnerStatus.Published &&
                             dinner.Schedule is not null &&
                             dinner.Schedule.EndAtUtc < endBeforeUtc)
            .ToList();
        return Task.FromResult(result);
    }

    public Task AddAsync(DinnerRoot dinner, CancellationToken cancellationToken = default)
    {
        Seed(dinner);
        return Task.CompletedTask;
    }

    public Task SaveAsync(
        DinnerRoot dinner, int expectedVersion, CancellationToken cancellationToken = default)
    {
        EnsureVersion(dinner.Id.Value, expectedVersion);
        Seed(dinner);
        return Task.CompletedTask;
    }

    private void EnsureVersion(Guid id, int expectedVersion)
    {
        if (_storedVersions.TryGetValue(id, out var storedVersion) &&
            storedVersion != expectedVersion)
        {
            throw new InvalidOperationException(
                $"Concurrency conflict on dinner {id}: expected {expectedVersion}, found {storedVersion}.");
        }
    }
}

public sealed class InMemoryBookingRepository : IBookingRepository
{
    private static readonly HashSet<BookingStatus> ActiveStatuses =
    [
        BookingStatus.Requested,
        BookingStatus.PendingHostApproval,
        BookingStatus.Confirmed
    ];

    private readonly Dictionary<Guid, BookingRoot> _bookings = [];
    private readonly Dictionary<Guid, int> _storedVersions = [];

    public IReadOnlyDictionary<Guid, BookingRoot> Bookings => _bookings;

    public void Reset()
    {
        _bookings.Clear();
        _storedVersions.Clear();
    }

    public void Seed(BookingRoot booking)
    {
        _bookings[booking.Id.Value] = booking;
        _storedVersions[booking.Id.Value] = booking.Version;
    }

    public BookingIdVo NextId() => BookingIdVo.CreateUnique();

    public Task<BookingRoot?> FindByIdAsync(
        BookingIdVo bookingId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_bookings.GetValueOrDefault(bookingId.Value));

    public Task<BookingRoot?> FindActiveByGuestAndDinnerAsync(
        BookingGuestId guestId,
        BookingDinnerId dinnerId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_bookings.Values.FirstOrDefault(booking =>
            booking.GuestId.Value == guestId.Value &&
            booking.DinnerId.Value == dinnerId.Value &&
            ActiveStatuses.Contains(booking.Status)));

    public Task<IReadOnlyList<BookingRoot>> FindActiveByDinnerAsync(
        BookingDinnerId dinnerId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<BookingRoot> result = _bookings.Values
            .Where(booking => booking.DinnerId.Value == dinnerId.Value &&
                              ActiveStatuses.Contains(booking.Status))
            .ToList();
        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<BookingRoot>> FindPendingExpiringBeforeAsync(
        DateTime expiresBeforeUtc, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<BookingRoot> result = _bookings.Values
            .Where(booking => booking.Status == BookingStatus.PendingHostApproval &&
                              booking.ApprovalDeadline is not null &&
                              booking.ApprovalDeadline.ExpiresAtUtc < expiresBeforeUtc)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<BookingRoot>> ListByGuestAsync(
        BookingGuestId guestId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<BookingRoot> result = _bookings.Values
            .Where(booking => booking.GuestId.Value == guestId.Value)
            .OrderByDescending(booking => booking.CreatedAtUtc)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<BookingRoot>> ListByDinnerAsync(
        BookingDinnerId dinnerId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<BookingRoot> result = _bookings.Values
            .Where(booking => booking.DinnerId.Value == dinnerId.Value)
            .OrderByDescending(booking => booking.CreatedAtUtc)
            .ToList();
        return Task.FromResult(result);
    }

    public Task AddAsync(BookingRoot booking, CancellationToken cancellationToken = default)
    {
        Seed(booking);
        return Task.CompletedTask;
    }

    public Task SaveAsync(
        BookingRoot booking, int expectedVersion, CancellationToken cancellationToken = default)
    {
        if (_storedVersions.TryGetValue(booking.Id.Value, out var storedVersion) &&
            storedVersion != expectedVersion)
        {
            throw new InvalidOperationException(
                $"Concurrency conflict on booking {booking.Id.Value}: expected {expectedVersion}, found {storedVersion}.");
        }

        Seed(booking);
        return Task.CompletedTask;
    }
}

public sealed class InMemoryReviewOpportunityRepository : IReviewOpportunityRepository
{
    private readonly Dictionary<Guid, ReviewOpportunity> _opportunities = [];
    private readonly Dictionary<Guid, int> _storedVersions = [];

    public IReadOnlyDictionary<Guid, ReviewOpportunity> Opportunities => _opportunities;

    public void Reset()
    {
        _opportunities.Clear();
        _storedVersions.Clear();
    }

    public void Seed(ReviewOpportunity opportunity)
    {
        _opportunities[opportunity.Id.Value] = opportunity;
        _storedVersions[opportunity.Id.Value] = opportunity.Version;
    }

    public Task<ReviewOpportunity?> FindByBookingIdAsync(
        BookingId bookingId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_opportunities.Values.FirstOrDefault(
            opportunity => opportunity.BookingId.Value == bookingId.Value));

    public Task<IReadOnlyList<ReviewOpportunity>> ListByReviewerAsync(
        Guid reviewerId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ReviewOpportunity> result = _opportunities.Values
            .Where(opportunity => opportunity.Slots.Any(
                slot => slot.Reviewer.UserId == reviewerId))
            .ToList();
        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<ReviewOpportunity>> FindOpenClosingBeforeAsync(
        DateTime closesBeforeUtc, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ReviewOpportunity> result = _opportunities.Values
            .Where(opportunity => opportunity.Window.ClosesAtUtc <= closesBeforeUtc &&
                                  opportunity.Slots.Any(slot => slot.Status == SlotStatus.Open))
            .ToList();
        return Task.FromResult(result);
    }

    public Task AddAsync(
        ReviewOpportunity opportunity, CancellationToken cancellationToken = default)
    {
        Seed(opportunity);
        return Task.CompletedTask;
    }

    public Task SaveAsync(
        ReviewOpportunity opportunity,
        int expectedVersion,
        CancellationToken cancellationToken = default)
    {
        if (_storedVersions.TryGetValue(opportunity.Id.Value, out var storedVersion) &&
            storedVersion != expectedVersion)
        {
            throw new InvalidOperationException(
                $"Concurrency conflict on review opportunity {opportunity.Id.Value}: expected {expectedVersion}, found {storedVersion}.");
        }

        Seed(opportunity);
        return Task.CompletedTask;
    }
}

public sealed class RecordingUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public void Reset() => SaveCount = 0;

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.CompletedTask;
    }
}
