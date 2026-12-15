// Small replacements for APIs and compiler support types that exist on .NET 5+ but not on .NET Framework 4.8.1.
// All of it is compiled out on newer targets, so the project can still multi-target later.
#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices {
    /// <summary>Lets the compiler emit `init` accessors and `record` types.</summary>
    internal static class IsExternalInit { }
}
#endif

#if !NET6_0_OR_GREATER
namespace System.Linq {
    internal static class EnumerableCompat {
        /// <summary>Enumerable.DistinctBy (.NET 6): the first element of each key wins.</summary>
        public static IEnumerable<TSource> DistinctBy<TSource, TKey>(
            this IEnumerable<TSource> source,
            Func<TSource, TKey> keySelector,
            IEqualityComparer<TKey>? comparer = null) {
            var seen = new HashSet<TKey>(comparer);
            foreach (TSource element in source) {
                if (seen.Add(keySelector(element)))
                    yield return element;
            }
        }
    }
}
#endif

#if !NETCOREAPP2_1_OR_GREATER
namespace System {
    internal static class StringCompat {
        /// <summary>string.StartsWith(char): ordinal, like the .NET Core overload.</summary>
        public static bool StartsWith(this string text, char value) => text.Length > 0 && text[0] == value;

        /// <summary>string.Contains(char): ordinal, like the .NET Core overload.</summary>
        public static bool Contains(this string text, char value) => text.IndexOf(value) >= 0;
    }
}
#endif
