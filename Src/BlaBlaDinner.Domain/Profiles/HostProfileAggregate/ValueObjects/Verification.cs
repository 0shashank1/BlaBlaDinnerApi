using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using ErrorOr;

namespace BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;

/// <summary>
/// Manual host verification (I-PRF-H2). Only an Admin may change it — enforced in the application
/// layer by role checks and here by requiring the acting admin's id.
/// </summary>
public sealed class Verification : ValueObject
{
    public VerificationStatus Status { get; }
    public DateTime? VerifiedAtUtc { get; }
    public Guid? VerifiedBy { get; }

    private Verification(VerificationStatus status, DateTime? verifiedAtUtc, Guid? verifiedBy)
    {
        Status = status;
        VerifiedAtUtc = verifiedAtUtc;
        VerifiedBy = verifiedBy;
    }

    public static Verification Unverified => new(VerificationStatus.Unverified, null, null);

    public ErrorOr<Verification> Verify(Guid adminId, DateTime utcNow)
    {
        if (adminId == Guid.Empty)
        {
            return Errors.Profile.Required("Verifier id");
        }

        return new Verification(VerificationStatus.Verified, utcNow, adminId);
    }

    public ErrorOr<Verification> Revoke(Guid adminId)
    {
        if (adminId == Guid.Empty)
        {
            return Errors.Profile.Required("Verifier id");
        }

        return new Verification(VerificationStatus.Revoked, null, adminId);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Status;
        yield return VerifiedAtUtc ?? DateTime.MinValue;
        yield return VerifiedBy ?? Guid.Empty;
    }
}
