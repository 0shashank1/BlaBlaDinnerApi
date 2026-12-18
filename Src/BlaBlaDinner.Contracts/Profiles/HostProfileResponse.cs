namespace BlaBlaDinner.Contracts.Profiles;

public record HostProfileResponse(
    Guid HostId,
    string DisplayName,
    string Bio,
    IReadOnlyList<string> Languages,
    IReadOnlyList<string> Cuisines,
    HomeBaseResponse HomeBase,
    string VerificationStatus,
    RatingResponse Rating);
