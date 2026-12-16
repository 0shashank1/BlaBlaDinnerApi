namespace BlaBlaDinner.Application.Common.Interfaces.Authentication;

public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string hash);
}
