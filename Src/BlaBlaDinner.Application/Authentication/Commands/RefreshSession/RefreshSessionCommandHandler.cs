using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Application.Common.Interfaces.Authentication;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Entities;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Authentication.Commands.RefreshSession;

public class RefreshSessionCommandHandler(
    IJwtTokenGenerator jwtTokenGenerator,
    IRefreshTokenService refreshTokenService,
    IUserAccountRepository userRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<RefreshSessionCommand, ErrorOr<AuthenticationResult>>
{
    private readonly IJwtTokenGenerator _jwtTokenGenerator = jwtTokenGenerator;
    private readonly IRefreshTokenService _refreshTokenService = refreshTokenService;
    private readonly IUserAccountRepository _userRepository = userRepository;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider = dateTimeProvider;

    public async Task<ErrorOr<AuthenticationResult>> Handle(
        RefreshSessionCommand command,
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

        var session = account.Sessions.SingleOrDefault(candidate => candidate.Id.Equals(principal.SessionId));
        if (session is null)
        {
            return Errors.IdentityAndAccess.SessionNotFound;
        }

        var expectedVersion = account.Version;

        // I-IAM-6: a rotated or expired token must not be accepted. Revoke the whole family
        // before reporting the error so the stolen token cannot be reused again.
        if (!session.IsActive(now) ||
            !_refreshTokenService.VerifyHash(command.RefreshToken, session.RefreshTokenHash))
        {
            account.RevokeAllSessions(now);
            await _userRepository.SaveAsync(account, expectedVersion, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Errors.IdentityAndAccess.SessionNotActive;
        }

        var refreshToken = _refreshTokenService.Generate(
            account.Id,
            session.Id,
            session.ExpiresAtUtc);

        var rotated = account.RotateSession(session.Id, refreshToken.Hash, now);
        if (rotated.IsError)
        {
            return rotated.Errors;
        }

        await _userRepository.SaveAsync(account, expectedVersion, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var accessToken = _jwtTokenGenerator.GenerateToken(account, session.Id);
        return new AuthenticationResult(
            account,
            accessToken.Value,
            refreshToken.Value,
            accessToken.ExpiresAtUtc,
            refreshToken.ExpiresAtUtc);
    }
}
