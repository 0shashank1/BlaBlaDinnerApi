using BlaBlaDinner.Domain.BillAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.GuestAggregate.ValueObjects;
using BlaBlaDinner.Domain.MenuReviewAggregate.ValueObjects;
using BlaBlaDinner.Domain.UserAggregate;

namespace BlaBlaDinner.Domain.GuestAggregate;

public sealed class Guest : AggregateRoot<GuestId>
{
    private Guest() { }

    private Guest(GuestId id, string firstName,
        string lastName,
        Url profileImage,
        AverageRating averageRating,
        UserId userId,
        List<DinnerId> upComingDinnerIds,
        List<DinnerId> pastDinnerIds,
        List<DinnerId> pendingDinnerIds,
        List<BillId> billIds,
        List<MenuReviewId> menuReviewIds,
        List<GuestRatingId> guestRatingIds) : base(id)
    {
        FirstName = firstName;
        LastName = lastName;
        ProfileImage = profileImage;
        AverageRating = averageRating;
        UserId = userId;
        _upComingDinnerIds = upComingDinnerIds;
        _pastDinnerIds = pastDinnerIds;
        _pendingDinnerIds = pendingDinnerIds;
        _billIds = billIds;
        _menuReviewIds = menuReviewIds;
        _guestRatingIds = guestRatingIds;

    }

    public string FirstName { get; } = default!;

    public string LastName { get; } = default!;

    public Url ProfileImage { get; } = default!;

    public AverageRating AverageRating { get; } = default!;

    public UserId UserId { get; } = default!;

    private readonly List<DinnerId> _upComingDinnerIds = [];

    private readonly List<DinnerId> _pastDinnerIds = [];

    private readonly List<DinnerId> _pendingDinnerIds = [];

    private readonly List<BillId> _billIds = [];

    private readonly List<MenuReviewId> _menuReviewIds = [];

    private readonly List<GuestRatingId> _guestRatingIds = [];


    public DateTime CreatedDateTime { get; }

    public DateTime UpdatedDateTime { get; }


    public IReadOnlyList<DinnerId> UpComingDinnerIds => _upComingDinnerIds.AsReadOnly();

    public IReadOnlyList<DinnerId> PastDinnerIds => _pastDinnerIds.AsReadOnly();

    public IReadOnlyList<DinnerId> PendingDinnerIds => _pendingDinnerIds.AsReadOnly();

    public IReadOnlyList<BillId> BillIds => _billIds.AsReadOnly();

    public IReadOnlyList<MenuReviewId> MenuReviewIds => _menuReviewIds.AsReadOnly();

    public IReadOnlyList<GuestRatingId> GuestRatingIds => _guestRatingIds.AsReadOnly();



    public static Guest Create(string firstName, string lastName, Url profileImage, UserId userId)
    {
        return new Guest(GuestId.CreateUnique(),
            firstName,
            lastName,
            profileImage,
            AverageRating.Create(0, 0),
            userId,
            [],
            [],
            [],
            [],
            [],
            []);
    }
}
