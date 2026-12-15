using BlaBlaDinner.Domain.BillAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.GuestAggregate.ValueObjects;
using BlaBlaDinner.Domain.GuestRatingAggregate.ValueObjects;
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
        List<DinnerId> dinnerIds,
        List<BillId> billIds,
        List<MenuReviewId> menuReviewIds,
        List<GuestRatingId> guestRatingIds,
        DateTime createdDateTime,
        DateTime updatedDateTime
    ) : base(id)
    {
        FirstName = firstName;
        LastName = lastName;
        ProfileImage = profileImage;
        AverageRating = averageRating;
        UserId = userId;
        _dinnerIds = dinnerIds;
        _billIds = billIds;
        _menuReviewIds = menuReviewIds;
        _guestRatingIds = guestRatingIds;
        CreatedDateTime = createdDateTime;
        UpdatedDateTime = updatedDateTime;

    }

    public string FirstName { get; private set; } = default!;

    public string LastName { get; private set; } = default!;

    public Url ProfileImage { get; private set; } = default!;

    public AverageRating AverageRating { get; private set; } = default!;

    public UserId UserId { get; private set; } = default!;

    private readonly List<DinnerId> _dinnerIds = [];

    private readonly List<BillId> _billIds = [];

    private readonly List<MenuReviewId> _menuReviewIds = [];

    private readonly List<GuestRatingId> _guestRatingIds = [];


    public DateTime CreatedDateTime { get; private set; }

    public DateTime UpdatedDateTime { get; private set; }

    public IReadOnlyList<DinnerId> DinnerIds => _dinnerIds.AsReadOnly();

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
            DateTime.UtcNow,
            DateTime.UtcNow
        );
    }
}
