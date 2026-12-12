using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.Dinner.Entities;
using BlaBlaDinner.Domain.Dinner.Enums;
using BlaBlaDinner.Domain.Dinner.ValueObjects;
using BlaBlaDinner.Domain.Host.ValueObjects;
using BlaBlaDinner.Domain.Menu.ValueObjects;

namespace BlaBlaDinner.Domain.Dinner;

public sealed class Dinner : AggregateRoot<DinnerId>
{
    public Dinner(DinnerId id) : base(id)
    {
    }

    public string Name { get; }

    public string Description { get; }

    public DateTime StartDateTime { get; }

    public DateTime EndDateTime { get; }

    public DateTime StartedDateTime { get; }

    public DateTime EndedDateTime { get; }

    public Status Status { get; }

    public bool IsPublic { get; } = true;

    public int MaxGuests { get; } = 10;

    public Price Price { get; }

    public HostId HostId { get; }

    public MenuId MenuId { get; }

    public Url ImageUrl { get; }

    public Rating AverageRating { get; }

    public Location Location { get; }

    private readonly List<Reservation> _reservation = new();

    public IReadOnlyList<Reservation> Reservations => _reservation.AsReadOnly();

    public DateTime CreatedDateTime { get; }

    public DateTime UpdatedDateTime { get; }




}
