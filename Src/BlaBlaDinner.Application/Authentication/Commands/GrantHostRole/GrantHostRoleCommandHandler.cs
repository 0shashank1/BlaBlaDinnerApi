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

namespace BlaBlaDinner.Application.Authentication.Commands.GrantHostRole;

public class GrantHostRoleCommandHandler(
    IJwtTokenGenerator jwtTokenGenerator,
    IRefreshTokenService refreshTokenService,
    IUserAccountRepository userRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<GrantHostRoleCommand, ErrorOr<AuthenticationResult>>
{
    private readonly IJwtTokenGenerator _jwtTokenGenerator = jwtTokenGenerator;
    private readonly IRefreshTokenService _refreshTokenService = refreshTokenService;
    private readonly IUserAccountRepository _userRepository = userRepository;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider = dateTimeProvider;

    public async Task<ErrorOr<AuthenticationResult>> Handle(
        GrantHostRoleCommand command,
        CancellationToken cancellationToken)
    {
        if (await _userRepository.FindByIdAsync(command.UserId, cancellationToken) is not UserAccount account)
        {
            return Errors.Authentication.InvalidAccessToken;
        }

        var now = _dateTimeProvider.UtcNow;
        var expectedVersion = account.Version;
        var grantResult = account.GrantHostRole(now);
        if (grantResult.IsError)
        {
            return grantResult.Errors;
        }

        var sessionId = SessionId.CreateUnique();
        var refreshToken = _refreshTokenService.Generate(
            account.Id,
            sessionId,
            now.AddDays(Session.RefreshTokenLifetimeDays));

        var session = account.StartSession(
            refreshToken.Hash,
            "host-role-grant",
            now,
            sessionId);
        if (session.IsError)
        {
            return session.Errors;
        }

        await _userRepository.SaveAsync(account, expectedVersion, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var accessToken = _jwtTokenGenerator.GenerateToken(account, sessionId);
        return new AuthenticationResult(
            account,
            accessToken.Value,
            refreshToken.Value,
            accessToken.ExpiresAtUtc,
            refreshToken.ExpiresAtUtc);
    }
}
