using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;

namespace BlaBlaDinner.Application.Common.Interfaces.Authentication;

public interface IJwtTokenGenerator
{
    string GenerateToken(UserAccount user);
}
