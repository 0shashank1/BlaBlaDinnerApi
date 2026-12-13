using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.UserAggregate;

public class User : AggregateRoot<UserId>
{
    public string FirstName { get; } = null!;

    public string LastName { get; } = null!;

    public string Email { get; } = null!;

    public string Password { get; } = null!;

    private User(UserId id, string firstName, string lastName, string email, string password) : base(id)
    {
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        Password = password;
    }

    public static User CreateUser(string firstName, string lastName, string email, string password)
    {
        return new User(UserId.CreateUnique(), firstName, lastName, email, password);
    }




}
