using BlaBlaDinner.Application.Admin.Common;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Admin.Commands.RevokeHostVerification;

/// <summary>
/// Admin-only host verification revocation. Idempotent and audited with HostVerificationRevoked.
/// </summary>
public class RevokeHostVerificationCommandHandler(
    IUserAccountRepository userRepository,
    IHostProfileRepository hostProfileRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<RevokeHostVerificationCommand, ErrorOr<HostProfile>>
{
    public async Task<ErrorOr<HostProfile>> Handle(
        RevokeHostVerificationCommand request,
        CancellationToken cancellationToken)
    {
        var admin = await AdminGuard.RequireAdminAsync(
            userRepository, request.ActorUserId, cancellationToken);
        if (admin.IsError) return admin.Errors;

        var hostId = HostId.Create(request.HostId);
        if (hostId.IsError) return hostId.Errors;

        var profile = await hostProfileRepository.FindByIdAsync(hostId.Value, cancellationToken);
        if (profile is null)
        {
            return Errors.Profile.NotFound("Host profile");
        }

        var expectedVersion = profile.Version;
        var revoke = profile.RevokeVerification(
            request.ActorUserId, dateTimeProvider.UtcNow, request.Reason);
        if (revoke.IsError) return revoke.Errors;

        if (profile.Version == expectedVersion)
        {
            return profile;
        }

        await hostProfileRepository.SaveAsync(profile, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return profile;
    }
}
