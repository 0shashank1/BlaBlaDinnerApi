using Mapster;
using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Contracts.Authentication;

namespace BlaBlaDinner.Api.Common.Mapping;

public class AuthenticationMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {

        config.NewConfig<AuthenticationResult, AuthenticationResponse>()
            .Map(dest => dest, src => src.User);
    }
}
