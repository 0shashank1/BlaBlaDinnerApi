using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.DinnerAggregate.Entities;
using BlaBlaDinner.Domain.DinnerAggregate.Enums;
using BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.HostAggregate.ValueObjects;
using BlaBlaDinner.Domain.MenuAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.DinnerAggregate;

public sealed class Dinner : AggregateRoot<DinnerId>
{

    private Dinner(
        DinnerId id,
        string name,
        string description,
        DateTime startDateTime,
        DateTime endDateTime,
        DateTime startedDateTime,
        DateTime endedDateTime,
        Status status,
        bool isPublic,
        int maxGuests,
        Price price,
        HostId hostId,
        MenuId menuId,
        Url imageUrl,
        Rating averageRating,
        Location location,
        List<Reservation> reservations,
        DateTime createdDateTime,
        DateTime updatedDateTime
    ) : base(id)
    {
        Name  = name;
        Description = description;
        StartDateTime = startDateTime;
        EndDateTime = endDateTime;
        StartedDateTime = startedDateTime;
        EndedDateTime = endedDateTime;
        Status = status;
        IsPublic = isPublic;
        MaxGuests = maxGuests;
        Price = price;
        HostId = hostId;
        MenuId = menuId;
        ImageUrl = imageUrl;
        AverageRating = averageRating;
        Location = location;
        _reservations = reservations;
        CreatedDateTime = createdDateTime;
        UpdatedDateTime = updatedDateTime;

    }
    public string Name { get; }

    public string Description { get; }

    public DateTime StartDateTime { get; }

    public DateTime EndDateTime { get; }

    public DateTime StartedDateTime { get; }

    public DateTime EndedDateTime { get; }

    public Status Status { get; }

    public bool IsPublic { get; }

    public int MaxGuests { get; }

    public Price Price { get; }

    public HostId HostId { get; }

    public MenuId MenuId { get; }

    public Url ImageUrl { get; }

    public Rating AverageRating { get; }

    public Location Location { get; }

    private readonly List<Reservation> _reservations;

    public IReadOnlyList<Reservation> Reservations => _reservations.AsReadOnly();

    public DateTime CreatedDateTime { get; }

    public DateTime UpdatedDateTime { get; }


    public static Dinner Create(
        string name,
        string description,
        DateTime startDateTime,
        DateTime endDateTime,
        Status status,
        bool isPublic,
        int maxGuests,
        Price price,
        HostId hostId,
        MenuId menuId,
        Url imageUrl,
        Rating averageRating,
        Location location)
    {
        return new Dinner(
            DinnerId.CreateUnique(),
            name,
            description,
            startDateTime,
            endDateTime,
            DateTime.MinValue,
            DateTime.MinValue,
            status,
            isPublic,
            maxGuests,
            price,
            hostId,
            menuId,
            imageUrl,
            Rating.Create(0),
            location,
            [],
            DateTime.UtcNow,
            DateTime.UtcNow
        );
    }


}
