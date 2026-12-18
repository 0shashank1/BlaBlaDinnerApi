using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Application.Common.Interfaces.Authentication;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Entities;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Authentication.Commands.GrantHostRole;

public class GrantHostRoleCommandHandler(
    IJwtTokenGenerator jwtTokenGenerator,
    IRefreshTokenService refreshTokenService,
    IUserAccountRepository userRepository,
    IGuestProfileRepository guestProfileRepository,
    IHostProfileRepository hostProfileRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<GrantHostRoleCommand, ErrorOr<AuthenticationResult>>
{
    private readonly IJwtTokenGenerator _jwtTokenGenerator = jwtTokenGenerator;
    private readonly IRefreshTokenService _refreshTokenService = refreshTokenService;
    private readonly IUserAccountRepository _userRepository = userRepository;
    private readonly IGuestProfileRepository _guestProfileRepository = guestProfileRepository;
    private readonly IHostProfileRepository _hostProfileRepository = hostProfileRepository;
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

        var displayName = await ResolveDisplayNameAsync(account.Id.Value, cancellationToken);
        if (displayName.IsError)
        {
            return displayName.Errors;
        }

        var hostId = HostId.Rehydrate(account.Id.Value);
        if (await _hostProfileRepository.FindByIdAsync(hostId, cancellationToken) is null)
        {
            var hostProfile = HostProfile.Create(hostId, account.Id.Value, displayName.Value, now);
            if (hostProfile.IsError)
            {
                return hostProfile.Errors;
            }

            await _hostProfileRepository.AddAsync(hostProfile.Value, cancellationToken);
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

    private async Task<ErrorOr<DisplayName>> ResolveDisplayNameAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var guestProfile = await _guestProfileRepository.FindByIdAsync(
            GuestId.Rehydrate(userId),
            cancellationToken);

        if (guestProfile is not null)
        {
            return guestProfile.DisplayName;
        }

        return DisplayName.Create($"Host {userId:N}");
    }
}
