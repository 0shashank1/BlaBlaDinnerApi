using ErrorOr;
using MediatR;
using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Application.Common.Interfaces.Authentication;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.UserAggregate;

namespace BlaBlaDinner.Application.Authentication.Queries.Login;


public class LoginQueryHandler(
    IJwtTokenGenerator jwtTokenGenerator,
    IUserRepository userRepository
) : IRequestHandler<LoginQuery, ErrorOr<AuthenticationResult>>
{

    private readonly IJwtTokenGenerator _jwtTokenGenerator = jwtTokenGenerator;
    private readonly IUserRepository _userRepository = userRepository;


    public async Task<ErrorOr<AuthenticationResult>> Handle(LoginQuery query, CancellationToken cancellationToken)
    {
        //1. validate the user exists.
        if (_userRepository.GetUserByEmail(query.Email) is not User user)
        {
            return Errors.Authentication.InvalidCredentials;

        }

        //2. validate the password is correct.
        if(user.Password != query.Password)
        {
            return Errors.Authentication.InvalidCredentials;
        }

        //3. create jwt token.
        var token = _jwtTokenGenerator.GenerateToken(user);
        return new AuthenticationResult(
            user,
            token
        );
    }
}
