using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace BlaBlaDinner.Infrastructure.Persistence.Configurations;

internal static class CollectionComparers
{
    public static ValueComparer<IReadOnlyList<T>> For<T>() =>
        new(
            (c1, c2) => ReferenceEquals(c1, c2) || (c1 != null && c2 != null && c1.SequenceEqual(c2)),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v != null ? v.GetHashCode() : 0)),
            c => (IReadOnlyList<T>)c.ToList());

    public static ValueComparer<List<T>> ForList<T>() =>
        new(
            (c1, c2) => ReferenceEquals(c1, c2) || (c1 != null && c2 != null && c1.SequenceEqual(c2)),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v != null ? v.GetHashCode() : 0)),
            c => c.ToList());

    public static ValueComparer<IReadOnlyCollection<T>> ForReadOnlyCollection<T>() =>
        new(
            (c1, c2) => ReferenceEquals(c1, c2) || (c1 != null && c2 != null && c1.SequenceEqual(c2)),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v != null ? v.GetHashCode() : 0)),
            c => (IReadOnlyCollection<T>)c.ToList());
}
