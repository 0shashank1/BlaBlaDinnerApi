namespace BlaBlaDinner.Application.Profiles.Common;

/// <summary>Locality-level home base supplied by a profile command.</summary>
public record HomeBaseCommand(
    string City,
    string? Region,
    string CountryCode);
