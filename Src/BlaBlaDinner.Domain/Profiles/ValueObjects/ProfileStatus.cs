using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Profiles.ValueObjects;

public sealed class ProfileStatus : Enumeration
{
    public static readonly ProfileStatus Active = new(1, "ACTIVE");

    private ProfileStatus(int id, string name) : base(id, name)
    {
    }
}
