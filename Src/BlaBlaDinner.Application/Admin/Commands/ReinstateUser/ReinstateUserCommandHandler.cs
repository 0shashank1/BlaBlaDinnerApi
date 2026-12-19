using BlaBlaDinner.Application.Admin.Common;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Admin.Commands.ReinstateUser;

/// <summary>
/// US-ADM-02: restores an account to ACTIVE and clears its failed-login security state.
/// Idempotent; guarded by optimistic concurrency.
/// </summary>
public class ReinstateUserCommandHandler(
    IUserAccountRepository userRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<ReinstateUserCommand, ErrorOr<UserAccount>>
{
    public async Task<ErrorOr<UserAccount>> Handle(
        ReinstateUserCommand request,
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
        account.Reinstate(dateTimeProvider.UtcNow);

        await userRepository.SaveAsync(account, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return account;
    }
}
