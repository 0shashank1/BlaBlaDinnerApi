namespace BlaBlaDinner.Application.Authentication.Common;

/// <summary>Signed access token together with its absolute expiry.</summary>
public record AccessToken(string Value, DateTime ExpiresAtUtc);
