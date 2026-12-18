namespace BlaBlaDinner.Contracts.Profiles;

public record HostProfileRequest(
    string DisplayName,
    string? Bio,
    IReadOnlyList<string>? Languages,
    IReadOnlyList<string>? Cuisines,
    HomeBaseRequest? HomeBase);
