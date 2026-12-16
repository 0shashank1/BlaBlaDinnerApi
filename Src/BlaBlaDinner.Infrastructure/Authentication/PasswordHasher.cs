using System.Security.Cryptography;
using BlaBlaDinner.Application.Common.Interfaces.Authentication;

namespace BlaBlaDinner.Infrastructure.Authentication;

/// <summary>
/// PBKDF2-SHA256 password hashing. The domain only stores the resulting string as a
/// PasswordHash; plain passwords never enter the aggregate.
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private const int Iterations = 100_000;
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const string Format = "v1";

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);

        return string.Join(
            '$',
            Format,
            Iterations.ToString(),
            Convert.ToBase64String(salt),
            Convert.ToBase64String(key));
    }

    public bool Verify(string password, string hash)
    {
        var parts = hash.Split('$');
        if (parts.Length != 4 ||
            parts[0] != Format ||
            !int.TryParse(parts[1], out var iterations) ||
            iterations < 1 ||
            !TryDecode(parts[2], out var salt) ||
            !TryDecode(parts[3], out var expected))
        {
            return false;
        }

        var actual = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);

        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    private static bool TryDecode(string value, out byte[] bytes)
    {
        var buffer = new byte[value.Length / 4 * 3 + 3];
        if (Convert.TryFromBase64String(value, buffer, out var written))
        {
            bytes = buffer[..written];
            return true;
        }

        bytes = [];
        return false;
    }
}
