using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Profiles.ValueObjects;

public sealed class VerificationStatus : Enumeration
{
    public static readonly VerificationStatus Unverified = new(1, "UNVERIFIED");
    public static readonly VerificationStatus Verified = new(2, "VERIFIED");
    public static readonly VerificationStatus Revoked = new(3, "REVOKED");

    private VerificationStatus(int id, string name) : base(id, name)
    {
    }
}
