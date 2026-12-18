using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Application.Common.Interfaces.Authentication;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Authentication.Commands.Logout;

public class LogoutCommandHandler(
    IRefreshTokenService refreshTokenService,
    IUserAccountRepository userRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<LogoutCommand, ErrorOr<LogoutResult>>
{
    private readonly IRefreshTokenService _refreshTokenService = refreshTokenService;
    private readonly IUserAccountRepository _userRepository = userRepository;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider = dateTimeProvider;

    public async Task<ErrorOr<LogoutResult>> Handle(
        LogoutCommand command,
        CancellationToken cancellationToken)
    {
        var now = _dateTimeProvider.UtcNow;

        var principalResult = _refreshTokenService.Validate(command.RefreshToken, now);
        if (principalResult.IsError)
        {
            return principalResult.Errors;
        }

        var principal = principalResult.Value;
        if (!principal.UserId.Equals(command.UserId))
        {
            return Errors.Authentication.InvalidRefreshToken;
        }

        if (await _userRepository.FindByIdAsync(command.UserId, cancellationToken) is not UserAccount account)
        {
            return Errors.IdentityAndAccess.SessionNotFound;
        }

        var expectedVersion = account.Version;

        if (command.All)
        {
            var hadSessions = account.Sessions.Any(session => session.RevokedAtUtc is null);
            account.RevokeAllSessions(now);
            await _userRepository.SaveAsync(account, expectedVersion, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return new LogoutResult(hadSessions);
        }

        var session = account.Sessions.SingleOrDefault(candidate => candidate.Id.Equals(principal.SessionId));
        if (session is null)
        {
            return Errors.IdentityAndAccess.SessionNotFound;
        }

        var newlyRevoked = !session.RevokedAtUtc.HasValue;
        var revoked = account.RevokeSession(session.Id, now);
        if (revoked.IsError)
        {
            return revoked.Errors;
        }

        await _userRepository.SaveAsync(account, expectedVersion, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new LogoutResult(newlyRevoked);
    }
}
