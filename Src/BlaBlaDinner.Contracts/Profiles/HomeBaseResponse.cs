namespace BlaBlaDinner.Contracts.Profiles;

public record HomeBaseResponse(
    string City,
    string? Region,
    string CountryCode);
