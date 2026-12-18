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

namespace BlaBlaDinner.Application.Authentication.Queries.Login;

public class LoginQueryHandler(
    IJwtTokenGenerator jwtTokenGenerator,
    IRefreshTokenService refreshTokenService,
    IPasswordHasher passwordHasher,
    IUserAccountRepository userRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<LoginQuery, ErrorOr<AuthenticationResult>>
{
    private readonly IJwtTokenGenerator _jwtTokenGenerator = jwtTokenGenerator;
    private readonly IRefreshTokenService _refreshTokenService = refreshTokenService;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;
    private readonly IUserAccountRepository _userRepository = userRepository;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider = dateTimeProvider;

    public async Task<ErrorOr<AuthenticationResult>> Handle(
        LoginQuery query,
        CancellationToken cancellationToken)
    {
        var email = EmailAddress.Create(query.Email);
        if (email.IsError)
        {
            return Errors.Authentication.InvalidCredentials;
        }

        if (await _userRepository.FindByEmailAsync(email.Value, cancellationToken) is not UserAccount user)
        {
            return Errors.Authentication.InvalidCredentials;
        }

        var passwordMatches = _passwordHasher.Verify(query.Password, user.PasswordHash.Value);
        var authenticated = user.Authenticate(passwordMatches, _dateTimeProvider.UtcNow);
        if (authenticated.IsError)
        {
            return authenticated.Errors;
        }

        if (!authenticated.Value)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Errors.Authentication.InvalidCredentials;
        }

        var now = _dateTimeProvider.UtcNow;
        var sessionId = SessionId.CreateUnique();
        var refreshToken = _refreshTokenService.Generate(
            user.Id,
            sessionId,
            now.AddDays(Session.RefreshTokenLifetimeDays));

        var session = user.StartSession(
            refreshToken.Hash,
            Device(query.Device, "login"),
            now,
            sessionId);
        if (session.IsError)
        {
            return session.Errors;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var accessToken = _jwtTokenGenerator.GenerateToken(user, sessionId);
        return new AuthenticationResult(
            user,
            accessToken.Value,
            refreshToken.Value,
            accessToken.ExpiresAtUtc,
            refreshToken.ExpiresAtUtc);
    }

    private static string Device(string? device, string fallback) =>
        string.IsNullOrWhiteSpace(device) ? fallback : device.Trim();
}
