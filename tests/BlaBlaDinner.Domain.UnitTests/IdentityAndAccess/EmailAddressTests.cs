using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.IdentityAndAccess;

public class EmailAddressTests
{
    [Fact]
    public void Create_WithValidEmail_NormalizesToLowercase()
    {
        var result = EmailAddress.Create("  User@Example.COM  ");

        Assert.False(result.IsError);
        Assert.Equal("user@example.com", result.Value.Value);
    }

    [Fact]
    public void Create_WithEmptyEmail_ReturnsError()
    {
        var result = EmailAddress.Create(" ");

        Assert.True(result.IsError);
        Assert.Equal("IAM.Required", result.FirstError.Code);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("a@@b.com")]
    [InlineData("@b.com")]
    [InlineData("a@")]
    [InlineData("a b@example.com")]
    public void Create_WithInvalidEmail_ReturnsError(string email)
    {
        var result = EmailAddress.Create(email);

        Assert.True(result.IsError);
        Assert.Equal("IAM.Invalid", result.FirstError.Code);
    }
}
