namespace BlaBlaDinner.Contracts.Profiles;

public record GuestProfileRequest(
    string DisplayName,
    string? Bio,
    IReadOnlyList<string>? DietaryPreferences,
    IReadOnlyList<string>? Allergies,
    HomeBaseRequest? HomeBase);
