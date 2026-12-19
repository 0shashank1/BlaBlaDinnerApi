using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Enums;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using ErrorOr;

namespace BlaBlaDinner.Application.Admin.Common;

/// <summary>
/// Defence in depth for moderation: the API enforces the ADMIN role with an authorization policy,
/// and handlers re-check the caller's persisted role so a handler invoked through any other
/// transport cannot bypass it.
/// </summary>
internal static class AdminGuard
{
    public static async Task<ErrorOr<Success>> RequireAdminAsync(
        IUserAccountRepository userRepository,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        if (actorUserId == Guid.Empty)
        {
            return Errors.Admin.Forbidden;
        }

        var actor = await userRepository.FindByIdAsync(
            UserId.Rehydrate(actorUserId), cancellationToken);
        if (actor is null || !actor.Roles.Contains(Role.Admin))
        {
            return Errors.Admin.Forbidden;
        }

        return Result.Success;
    }
}
