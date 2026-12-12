using BlaBlaDinner.Domain.User;

namespace BlaBlaDinner.Application.Common.Interfaces.Persistence;

public interface IUserRepository
{
    User? GetUserByEmail(string email);

    void Add(User user);
}
