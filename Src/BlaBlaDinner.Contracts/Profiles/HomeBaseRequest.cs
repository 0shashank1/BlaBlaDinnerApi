namespace BlaBlaDinner.Contracts.Profiles;

public record HomeBaseRequest(
    string City,
    string? Region,
    string CountryCode);
