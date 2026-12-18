using BlaBlaDinner.Application.Authentication.Commands.Logout;
using BlaBlaDinner.Application.Authentication.Commands.RefreshSession;
using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Contracts.Authentication;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using Mapster;

namespace BlaBlaDinner.Api.Common.Mapping;

public class AuthenticationMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<AuthenticationResult, AuthenticationResponse>()
            .Map(dest => dest.Id, src => src.User.Id.Value)
            .Map(dest => dest.Email, src => src.User.Email.Value)
            .Map(dest => dest.Roles, src => src.User.Roles.Select(role => role.Name).ToList())
            .Map(dest => dest.Token, src => src.Token)
            .Map(dest => dest.RefreshToken, src => src.RefreshToken)
            .Map(dest => dest.ExpiresAt, src => src.TokenExpiresAtUtc)
            .Map(dest => dest.RefreshTokenExpiresAt, src => src.RefreshTokenExpiresAtUtc);

        config.NewConfig<(RefreshTokenRequest Request, UserId UserId), RefreshSessionCommand>()
            .Map(dest => dest.UserId, src => src.UserId)
            .Map(dest => dest.RefreshToken, src => src.Request.RefreshToken);

        config.NewConfig<(LogoutRequest Request, UserId UserId), LogoutCommand>()
            .Map(dest => dest.UserId, src => src.UserId)
            .Map(dest => dest.RefreshToken, src => src.Request.RefreshToken)
            .Map(dest => dest.All, src => src.Request.All);
    }
}
