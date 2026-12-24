namespace Plumix.InAppPurchase;

/// <summary>
/// Value equality of the collections inside the store wrappers (Dart's <c>listEquals</c> and
/// <c>DeepCollectionEquality</c>): a C# record compares its lists by reference.
/// </summary>
internal static class ValueEquality
{
    public static bool ListEquals<T>(IReadOnlyList<T>? a, IReadOnlyList<T>? b) =>
        ReferenceEquals(a, b) || (a is not null && b is not null && a.SequenceEqual(b));

    public static int ListHash<T>(IReadOnlyList<T>? list)
    {
        if (list is null)
            return 0;

        var hash = new HashCode();
        foreach (var item in list)
            hash.Add(item);
        return hash.ToHashCode();
    }

    /// <summary>Dictionaries and lists by content, at any depth; the rest by <see cref="object.Equals(object)"/>.</summary>
    public static bool DeepEquals(object? a, object? b) => (a, b) switch
    {
        (IReadOnlyDictionary<string, object?> x, IReadOnlyDictionary<string, object?> y) =>
            x.Count == y.Count && x.All(pair => y.TryGetValue(pair.Key, out var other) && DeepEquals(pair.Value, other)),
        (IReadOnlyList<object?> x, IReadOnlyList<object?> y) =>
            x.Count == y.Count && x.Zip(y).All(pair => DeepEquals(pair.First, pair.Second)),
        _ => Equals(a, b)
    };
}
