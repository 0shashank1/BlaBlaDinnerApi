namespace BlaBlaDinner.Contracts.Profiles;

public record GuestProfileResponse(
    Guid GuestId,
    string DisplayName,
    string Bio,
    IReadOnlyList<string> DietaryPreferences,
    IReadOnlyList<string> Allergies,
    HomeBaseResponse HomeBase,
    ReliabilityStatsResponse ReliabilityStats,
    RatingResponse Rating);
