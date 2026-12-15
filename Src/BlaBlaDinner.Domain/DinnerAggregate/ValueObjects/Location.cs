using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;

public sealed class Location : ValueObject
{
    public string Name { get; }

    public string Address { get; }

    public decimal Latitude { get; }

    public decimal Longitude { get; }

    private Location(string name, string address, decimal latitude, decimal longitude)
    {
        Name = name;
        Address = address;
        Latitude = latitude;
        Longitude = longitude;
    }


    public static Location CreateLocation(string name, string address, decimal latitude, decimal longitude)
    {
        return new Location(name, address, latitude, longitude);
    }


    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Name;
        yield return Address;
        yield return Latitude;
        yield return Longitude;

    }
}
