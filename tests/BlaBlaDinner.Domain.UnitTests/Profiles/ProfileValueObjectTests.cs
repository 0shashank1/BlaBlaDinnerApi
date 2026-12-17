using BlaBlaDinner.Domain.Profiles.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Profiles;

public class ProfileValueObjectTests
{
    [Fact]
    public void DisplayName_Create_TrimsAndValidates()
    {
        var result = DisplayName.Create("  Chef Sam  ");

        Assert.False(result.IsError);
        Assert.Equal("Chef Sam", result.Value.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("A")]
    public void DisplayName_Create_Invalid_ReturnsError(string name)
    {
        var result = DisplayName.Create(name);

        Assert.True(result.IsError);
    }

    [Fact]
    public void Bio_Create_TrimsAndAllowsEmpty()
    {
        var result = Bio.Create("  hello  ");

        Assert.False(result.IsError);
        Assert.Equal("hello", result.Value.Value);
        Assert.Equal(string.Empty, Bio.Create(null).Value.Value);
    }

    [Fact]
    public void Bio_Create_TooLong_ReturnsError()
    {
        var result = Bio.Create(new string('a', 1001));

        Assert.True(result.IsError);
        Assert.Equal("Profile.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void HomeBase_Create_NormalizesCountryCode()
    {
        var result = HomeBase.Create("Bengaluru", "KA", "in");

        Assert.False(result.IsError);
        Assert.Equal("Bengaluru", result.Value.City);
        Assert.Equal("KA", result.Value.Region);
        Assert.Equal("IN", result.Value.CountryCode);
    }

    [Fact]
    public void HomeBase_Create_InvalidCountry_ReturnsError()
    {
        var result = HomeBase.Create("Bengaluru", null, "IND");

        Assert.True(result.IsError);
        Assert.Equal("Profile.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void RatingSnapshot_Create_RoundsAndValidates()
    {
        var ok = RatingSnapshot.Create(4.456m, 10);
        Assert.False(ok.IsError);
        Assert.Equal(4.46m, ok.Value.Average);
        Assert.Equal(10, ok.Value.Count);

        var bad = RatingSnapshot.Create(6m, 1);
        Assert.True(bad.IsError);
        Assert.Equal("Profile.Invalid", bad.FirstError.Code);
    }
}
