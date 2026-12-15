using BlaBlaDinner.Domain.UserAggregate;

namespace BlaBlaDinner.Application.Common.Interfaces.Authentication;

public interface IJwtTokenGenerator
{
    string GenerateToken(User user);
}
