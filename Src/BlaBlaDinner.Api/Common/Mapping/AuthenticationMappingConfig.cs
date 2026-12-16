using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Contracts.Authentication;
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
            .Map(dest => dest.Token, src => src.Token);
    }
}
