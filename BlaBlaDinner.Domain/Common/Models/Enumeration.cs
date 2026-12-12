
namespace BlaBlaDinner.Domain.Common.Models;

public abstract class Enumeration
{
    protected Enumeration(int id, string name)
    {
        Id = id;
        Name = name;
    }

    public int Id { get; }

    public string Name { get; }

    public override string ToString() => Name;

    public override bool Equals(object? obj)
    {
        return obj is Enumeration other &&
               GetType() == other.GetType() &&
               Id == other.Id;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(GetType(), Id);
    }

    public static bool operator ==(
        Enumeration? left,
        Enumeration? right) =>
        Equals(left, right);

    public static bool operator !=(
        Enumeration? left,
        Enumeration? right) =>
        !Equals(left, right);
}
