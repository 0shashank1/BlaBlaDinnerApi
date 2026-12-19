using BlaBlaDinner.Application.Admin.Common;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Admin.Commands.SuspendUser;

/// <summary>
/// US-ADM-01: an admin suspends an account. Suspension revokes every session inside the
/// aggregate, so existing access and refresh tokens cannot be used afterwards (I-IAM-3).
/// The transition is idempotent and guarded by optimistic concurrency.
/// </summary>
public class SuspendUserCommandHandler(
    IUserAccountRepository userRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<SuspendUserCommand, ErrorOr<UserAccount>>
{
    public async Task<ErrorOr<UserAccount>> Handle(
        SuspendUserCommand request,
        CancellationToken cancellationToken)
    {
        var actor = await AdminGuard.RequireAdminAsync(
            userRepository, request.ActorUserId, cancellationToken);
        if (actor.IsError) return actor.Errors;

        // An admin locking themselves out would leave the tenant without a moderator.
        if (request.ActorUserId == request.UserId)
        {
            return Errors.Admin.CannotSuspendSelf;
        }

        var userId = UserId.Create(request.UserId);
        if (userId.IsError) return userId.Errors;

        var account = await userRepository.FindByIdAsync(userId.Value, cancellationToken);
        if (account is null)
        {
            return Errors.Common.NotFound("IAM.UserNotFound", "User was not found.");
        }

        var expectedVersion = account.Version;
        account.Suspend(request.Reason.Trim(), dateTimeProvider.UtcNow);

        await userRepository.SaveAsync(account, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return account;
    }
}
