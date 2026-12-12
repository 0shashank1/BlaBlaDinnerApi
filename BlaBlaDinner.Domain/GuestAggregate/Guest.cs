using BlaBlaDinner.Domain.Bill.ValueObjects;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.GuestAggregate.ValueObjects;
using BlaBlaDinner.Domain.MenuReviewAggregate.ValueObjects;
using BlaBlaDinner.Domain.UserAggregate;

namespace BlaBlaDinner.Domain.GuestAggregate;

public sealed class Guest : AggregateRoot<GuestId>
{

    public Guest(GuestId id) : base(id)
    {
    }

    public string FirstName { get; }

    public string LastName { get; }

    public Url ProfileImage { get; }

    public Rating AverageRating { get; }

    public UserId UserId { get; }

    private readonly List<DinnerId> _upComingDinnerIds = new();

    private readonly List<DinnerId> _pastDinnerIds = new();

    private readonly List<DinnerId> _pendingDinnerIds = new();

    private readonly List<BillId> _billIds = new();

    private readonly List<MenuReviewId> _menuReviewIds = new();

    private readonly List<GuestRatingId> _guestRatingIds = new();


    public DateTime CreatedDateTime { get; }

    public DateTime UpdatedDateTime { get; }


    public IReadOnlyList<DinnerId> UpComingDinnerIds => _upComingDinnerIds.AsReadOnly();

    public IReadOnlyList<DinnerId> PastDinnerIds => _pastDinnerIds.AsReadOnly();

    public IReadOnlyList<DinnerId> PendingDinnerIds => _pendingDinnerIds.AsReadOnly();

    public IReadOnlyList<BillId> BillIds => _billIds.AsReadOnly();

    public IReadOnlyList<MenuReviewId> MenuReviewIds => _menuReviewIds.AsReadOnly();

    public IReadOnlyList<GuestRatingId> GuestRatingIds => _guestRatingIds.AsReadOnly();


}
