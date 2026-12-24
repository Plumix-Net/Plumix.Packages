// Dart parity source (reference): pub.dev/packages/collection (DeepCollectionEquality), which provider compares
// selected values with

using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace Plumix.Provider;

/// <summary>Equality that compares lists, dictionaries, sets and other sequences by their items, recursively.</summary>
internal static class DeepEquality
{
    public static bool AreEqual(object? left, object? right)
    {
        if (Equals(left, right))
        {
            return true;
        }

        return (left, right) switch
        {
            (string, _) or (_, string) => false,
            (IDictionary a, IDictionary b) => DictionariesEqual(a, b),
            (IDictionary, _) or (_, IDictionary) => false,
            (IEnumerable a, IEnumerable b) => IsSet(a) && IsSet(b) ? SetsEqual(a, b) : SequencesEqual(a, b),
            _ => false,
        };
    }

    private static bool DictionariesEqual(IDictionary left, IDictionary right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        foreach (DictionaryEntry entry in left)
        {
            if (!right.Contains(entry.Key) || !AreEqual(entry.Value, right[entry.Key]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool SequencesEqual(IEnumerable left, IEnumerable right)
    {
        IEnumerator a = left.GetEnumerator();
        IEnumerator b = right.GetEnumerator();
        try
        {
            while (true)
            {
                bool hasNext = a.MoveNext();
                if (hasNext != b.MoveNext())
                {
                    return false;
                }

                if (!hasNext)
                {
                    return true;
                }

                if (!AreEqual(a.Current, b.Current))
                {
                    return false;
                }
            }
        }
        finally
        {
            (a as IDisposable)?.Dispose();
            (b as IDisposable)?.Dispose();
        }
    }

    private static bool SetsEqual(IEnumerable left, IEnumerable right)
    {
        List<object?> unmatched = [.. right];
        foreach (object? item in left)
        {
            int index = unmatched.FindIndex(other => AreEqual(item, other));
            if (index < 0)
            {
                return false;
            }

            unmatched.RemoveAt(index);
        }

        return unmatched.Count == 0;
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2075",
        Justification = "A set whose interface was trimmed away is compared in order: at worst one extra rebuild.")]
    private static bool IsSet(IEnumerable value)
        => Array.Exists(
            value.GetType().GetInterfaces(),
            candidate => candidate.IsGenericType
                         && (candidate.GetGenericTypeDefinition() == typeof(ISet<>)
                             || candidate.GetGenericTypeDefinition() == typeof(IReadOnlySet<>)));
}
