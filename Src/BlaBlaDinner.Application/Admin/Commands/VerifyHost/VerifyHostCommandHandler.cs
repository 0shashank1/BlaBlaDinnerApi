using BlaBlaDinner.Application.Admin.Common;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Admin.Commands.VerifyHost;

/// <summary>
/// Admin-only host verification (I-PRF-H2). Idempotent and audited with HostVerified, guarded by
/// both the API role policy and AdminGuard's persisted-role check.
/// </summary>
public class VerifyHostCommandHandler(
    IUserAccountRepository userRepository,
    IHostProfileRepository hostProfileRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<VerifyHostCommand, ErrorOr<HostProfile>>
{
    public async Task<ErrorOr<HostProfile>> Handle(
        VerifyHostCommand request,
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
        var verify = profile.Verify(
            request.ActorUserId, dateTimeProvider.UtcNow, request.Reason);
        if (verify.IsError) return verify.Errors;

        if (profile.Version == expectedVersion)
        {
            return profile;
        }

        await hostProfileRepository.SaveAsync(profile, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return profile;
    }
}
