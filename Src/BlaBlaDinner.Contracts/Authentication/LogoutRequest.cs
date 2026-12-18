namespace BlaBlaDinner.Contracts.Authentication;

public record LogoutRequest(string RefreshToken, bool All = false);
