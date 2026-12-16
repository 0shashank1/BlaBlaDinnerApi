using System.Reflection;
using ErrorOr;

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

    /// <summary>
    /// Looks up a smart enum by its persisted name. Returns an error instead of throwing when
    /// the stored value is not part of the domain vocabulary.
    /// </summary>
    public static ErrorOr<T> FromName<T>(string name) where T : Enumeration
    {
        var value = typeof(T)
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
            .Select(field => field.GetValue(null))
            .OfType<T>()
            .FirstOrDefault(candidate => candidate.Name == name);

        return value is null
            ? Error.Validation("Common.UnknownEnumeration", $"Unknown {typeof(T).Name} '{name}'.")
            : value;
    }

    /// <summary>
    /// Trusted smart-enum construction for repository materialisation. Persisted values are
    /// written by the domain, so malformed rows are not expected; malformed names produce a
    /// default instance rather than an exception during materialisation.
    /// </summary>
    public static T Rehydrate<T>(string name) where T : Enumeration
    {
        var result = FromName<T>(name);
        return result.IsError ? default! : result.Value;
    }
}
