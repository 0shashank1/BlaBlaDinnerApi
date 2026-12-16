using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Application.Common.Interfaces.Authentication;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Authentication.Queries.Login;

public class LoginQueryHandler(
    IJwtTokenGenerator jwtTokenGenerator,
    IPasswordHasher passwordHasher,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<LoginQuery, ErrorOr<AuthenticationResult>>
{
    private readonly IJwtTokenGenerator _jwtTokenGenerator = jwtTokenGenerator;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;
    private readonly IUserRepository _userRepository = userRepository;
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

        if (await _userRepository.GetUserByEmailAsync(email.Value.Value, cancellationToken) is not UserAccount user)
        {
            return Errors.Authentication.InvalidCredentials;
        }

        var passwordMatches = _passwordHasher.Verify(query.Password, user.PasswordHash.Value);
        var authenticated = user.Authenticate(passwordMatches, _dateTimeProvider.UtcNow);
        if (authenticated.IsError)
        {
            return authenticated.Errors;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (!authenticated.Value)
        {
            return Errors.Authentication.InvalidCredentials;
        }

        var token = _jwtTokenGenerator.GenerateToken(user);
        return new AuthenticationResult(user, token);
    }
}
