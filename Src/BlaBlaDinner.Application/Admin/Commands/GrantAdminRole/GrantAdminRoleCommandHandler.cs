using BlaBlaDinner.Application.Admin.Common;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Admin.Commands.GrantAdminRole;

/// <summary>
/// Grants the ADMIN role to an existing account. The transition is idempotent, audited via
/// AdminRoleGranted, and guarded by both API role policy and persisted-role AdminGuard.
/// </summary>
public class GrantAdminRoleCommandHandler(
    IUserAccountRepository userRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<GrantAdminRoleCommand, ErrorOr<UserAccount>>
{
    public async Task<ErrorOr<UserAccount>> Handle(
        GrantAdminRoleCommand request,
        CancellationToken cancellationToken)
    {
        var admin = await AdminGuard.RequireAdminAsync(
            userRepository, request.ActorUserId, cancellationToken);
        if (admin.IsError) return admin.Errors;

        var userId = UserId.Create(request.UserId);
        if (userId.IsError) return userId.Errors;

        var account = await userRepository.FindByIdAsync(userId.Value, cancellationToken);
        if (account is null)
        {
            return Errors.Common.NotFound("IAM.UserNotFound", "User was not found.");
        }

        var expectedVersion = account.Version;
        var grant = account.GrantAdminRole(
            request.ActorUserId,
            request.Reason,
            dateTimeProvider.UtcNow);
        if (grant.IsError) return grant.Errors;

        if (account.Version == expectedVersion)
        {
            // Idempotent no-op: account already had ADMIN and raised no event.
            return account;
        }

        await userRepository.SaveAsync(account, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return account;
    }
}
