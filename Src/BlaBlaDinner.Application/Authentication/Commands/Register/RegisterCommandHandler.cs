using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Application.Common.Interfaces.Authentication;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Authentication.Commands.Register;

public class RegisterCommandHandler(
    IJwtTokenGenerator jwtTokenGenerator,
    IPasswordHasher passwordHasher,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<RegisterCommand, ErrorOr<AuthenticationResult>>
{
    private readonly IJwtTokenGenerator _jwtTokenGenerator = jwtTokenGenerator;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;
    private readonly IUserRepository _userRepository = userRepository;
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

        if (await _userRepository.GetUserByEmailAsync(email.Value.Value, cancellationToken) is not null)
        {
            return Errors.IdentityAndAccess.DuplicateEmail;
        }

        var passwordHash = PasswordHash.Create(_passwordHasher.Hash(command.Password));
        if (passwordHash.IsError)
        {
            return passwordHash.Errors;
        }

        var account = UserAccount.Register(email.Value, passwordHash.Value, _dateTimeProvider.UtcNow);
        if (account.IsError)
        {
            return account.Errors;
        }

        await _userRepository.AddAsync(account.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var token = _jwtTokenGenerator.GenerateToken(account.Value);
        return new AuthenticationResult(account.Value, token);
    }
}
