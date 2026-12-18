using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Application.Common.Interfaces.Authentication;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Entities;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Authentication.Commands.Register;

public class RegisterCommandHandler(
    IJwtTokenGenerator jwtTokenGenerator,
    IRefreshTokenService refreshTokenService,
    IPasswordHasher passwordHasher,
    IUserAccountRepository userRepository,
    IGuestProfileRepository guestProfileRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<RegisterCommand, ErrorOr<AuthenticationResult>>
{
    private readonly IJwtTokenGenerator _jwtTokenGenerator = jwtTokenGenerator;
    private readonly IRefreshTokenService _refreshTokenService = refreshTokenService;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;
    private readonly IUserAccountRepository _userRepository = userRepository;
    private readonly IGuestProfileRepository _guestProfileRepository = guestProfileRepository;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider = dateTimeProvider;

    public async Task<ErrorOr<AuthenticationResult>> Handle(
        RegisterCommand command,
        CancellationToken cancellationToken)
    {
        var email = EmailAddress.Create(command.Email);
        if (email.IsError)
        {
            return email.Errors;
        }

        if (await _userRepository.ExistsByEmailAsync(email.Value, cancellationToken))
        {
            return Errors.IdentityAndAccess.DuplicateEmail;
        }

        var passwordHash = PasswordHash.Create(_passwordHasher.Hash(command.Password));
        if (passwordHash.IsError)
        {
            return passwordHash.Errors;
        }

        var now = _dateTimeProvider.UtcNow;

        var account = UserAccount.Register(email.Value, passwordHash.Value, now);
        if (account.IsError)
        {
            return account.Errors;
        }

        var displayName = DisplayName.Create($"{command.FirstName} {command.LastName}");
        if (displayName.IsError)
        {
            return displayName.Errors;
        }

        var guestId = GuestId.Create(account.Value.Id.Value);
        if (guestId.IsError)
        {
            return guestId.Errors;
        }

        var profile = GuestProfile.Create(
            guestId.Value,
            account.Value.Id.Value,
            displayName.Value,
            now);
        if (profile.IsError)
        {
            return profile.Errors;
        }

        var sessionId = SessionId.CreateUnique();
        var refreshToken = _refreshTokenService.Generate(
            account.Value.Id,
            sessionId,
            now.AddDays(Session.RefreshTokenLifetimeDays));

        var session = account.Value.StartSession(
            refreshToken.Hash,
            Device(command.Device, "registration"),
            now,
            sessionId);
        if (session.IsError)
        {
            return session.Errors;
        }

        await _userRepository.AddAsync(account.Value, cancellationToken);
        await _guestProfileRepository.AddAsync(profile.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var accessToken = _jwtTokenGenerator.GenerateToken(account.Value, sessionId);
        return new AuthenticationResult(
            account.Value,
            accessToken.Value,
            refreshToken.Value,
            accessToken.ExpiresAtUtc,
            refreshToken.ExpiresAtUtc);
    }

    private static string Device(string? device, string fallback) =>
        string.IsNullOrWhiteSpace(device) ? fallback : device.Trim();
}
