using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;

public sealed class Location : ValueObject
{
    string Name { get; }

    string Address { get; }

    decimal Latitude { get; }

    decimal Longitude { get; }

    Location(string name, string address, decimal latitude, decimal longitude)
    {
        Name = name;
        Address = address;
        Latitude = latitude;
        Longitude = longitude;
    }


    public static Location CreateLocation()
    {
        return new Location("Dan's Pizza Place", "Berlin, Germany", 52.520008m, 13.404954m);
    }


    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Name;
        yield return Address;
        yield return Latitude;
        yield return Longitude;

    }
}

//
// "location": {
//     "name": "Dan's Pizza Place",
//     "address": "Berlin, Germany",
//     "latitude": 52.520008,
//     "longitude": 13.404954
// },
