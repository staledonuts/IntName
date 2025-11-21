using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System;
using System.Threading;

namespace DonutPackage.Utils
{
    /// <summary>
    /// A lightweight string handle system for extremely fast string comparisons and efficient memory usage through string interning.
    /// An integer-based name lookup system.
    /// </summary>
    public readonly struct IntName : IEquatable<IntName>, IComparable<IntName>
    {
        private readonly int _index;

        /// <summary>
        /// Represents an invalid/empty IntName
        /// </summary>
        public static readonly IntName None = new IntName(0);

        /// <summary>
        /// Gets whether this IntName is valid (not None)
        /// </summary>
        public bool IsValid => _index != 0;

        /// <summary>
        /// Gets whether this IntName represents None/empty
        /// </summary>
        public bool IsNone => _index == 0;

        private IntName(int index)
        {
            _index = index;
        }

        /// <summary>
        /// Creates an IntName from a string. Automatically interns the string if not already present.
        /// </summary>
        /// <param name="text">The string to convert to an IntName</param>
        /// <returns>An IntName handle for the string</returns>
        public static IntName FromString(string text)
        {
            if (string.IsNullOrEmpty(text))
                return None;

            return new IntName(IntNameTable.GetOrCreateIndex(text));
        }

        /// <summary>
        /// Creates an IntName from a string with case sensitivity option
        /// </summary>
        /// <param name="text">The string to convert</param>
        /// <param name="caseSensitive">Whether to treat the string as case sensitive</param>
        /// <returns>An IntName handle for the string</returns>
        public static IntName FromString(string text, bool caseSensitive)
        {
            if (string.IsNullOrEmpty(text))
                return None;

            if (!caseSensitive)
                text = text.ToLowerInvariant();

            return new IntName(IntNameTable.GetOrCreateIndex(text));
        }

        /// <summary>
        /// Gets the original string value of this IntName
        /// </summary>
        /// <returns>The string this IntName represents</returns>
        public override string ToString()
        {
            return IntNameTable.GetString(_index);
        }

        /// <summary>
        /// Fast equality comparison - compares indices instead of strings
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(IntName other)
        {
            return _index == other._index;
        }

        /// <summary>
        /// Fast comparison for sorting
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CompareTo(IntName other)
        {
            return _index.CompareTo(other._index);
        }

        public override bool Equals(object obj)
        {
            return obj is IntName other && Equals(other);
        }

        public override int GetHashCode()
        {
            return _index;
        }

        // Operators for convenience
        public static bool operator ==(IntName left, IntName right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(IntName left, IntName right)
        {
            return !left.Equals(right);
        }

        public static bool operator <(IntName left, IntName right)
        {
            return left.CompareTo(right) < 0;
        }

        public static bool operator >(IntName left, IntName right)
        {
            return left.CompareTo(right) > 0;
        }

        /// <summary>
        /// Implicit conversion from string to IntName for convenience.
        /// 
        /// PERFORMANCE NOTE: String literal conversion happens once and is cached in the global IntName table.
        /// For best performance in hot paths, prefer using pre-created IntName constants
        /// or create static readonly IntName fields instead of passing string literals repeatedly.
        /// 
        /// Example (good): private static readonly IntName Progress = "progress";
        /// Example (acceptable): helper.SetFloat("progress", 0.5f);  // Converted once, then cached
        /// Example (bad): for (int i = 0; i &lt; 1000; i++) helper.SetFloat("progress", i);  // Lookup overhead
        /// </summary>
        public static implicit operator IntName(string text)
        {
            return FromString(text);
        }

        // Explicit conversion to string
        public static explicit operator string(IntName intName)
        {
            return intName.ToString();
        }
    }

    /// <summary>
    /// Internal string table that manages the global string registry for IntNames.
    /// Thread-safe and optimized for fast lookups.
    /// </summary>
    internal static class IntNameTable
    {
        private static readonly ConcurrentDictionary<string, int> _stringToIndex = new();
        private static readonly ConcurrentDictionary<int, string> _indexToString = new();
        private static int _nextIndex = 1; // Start at 1, reserve 0 for None

        static IntNameTable()
        {
            // Reserve index 0 for None/empty
            _indexToString[0] = string.Empty;
        }

        /// <summary>
        /// Gets or creates an index for the given string
        /// </summary>
        internal static int GetOrCreateIndex(string text)
        {
            if (_stringToIndex.TryGetValue(text, out int existingIndex))
            {
                return existingIndex;
            }

            // Create new entry
            int newIndex = Interlocked.Increment(ref _nextIndex);
            
            // Use GetOrAdd to handle race conditions
            int actualIndex = _stringToIndex.GetOrAdd(text, newIndex);
            
            if (actualIndex == newIndex)
            {
                // We won the race, add to reverse lookup
                _indexToString[newIndex] = text;
            }

            return actualIndex;
        }

        /// <summary>
        /// Gets the string for the given index
        /// </summary>
        internal static string GetString(int index)
        {
            return _indexToString.TryGetValue(index, out string text) ? text : string.Empty;
        }

        /// <summary>
        /// Gets statistics about the IntName table
        /// </summary>
        internal static IntNameTableStats GetStats()
        {
            return new IntNameTableStats
            {
                UniqueStringsCount = _stringToIndex.Count,
                NextIndex = _nextIndex,
                MemoryEstimate = EstimateMemoryUsage()
            };
        }

        private static long EstimateMemoryUsage()
        {
            long totalBytes = 0;
            
            foreach (var kvp in _stringToIndex)
            {
                // Rough estimate: string chars * 2 (UTF-16) + overhead
                totalBytes += (kvp.Key.Length * 2) + 32; // 32 bytes overhead estimate
            }
            
            return totalBytes;
        }
    }

    /// <summary>
    /// Statistics about the IntName table usage
    /// </summary>
    public struct IntNameTableStats
    {
        public int UniqueStringsCount { get; internal set; }
        public int NextIndex { get; internal set; }
        public long MemoryEstimate { get; internal set; }

        public override string ToString()
        {
            return $"IntNameTable: {UniqueStringsCount} unique strings, ~{MemoryEstimate / 1024}KB memory";
        }
    }

    /// <summary>
    /// Extension methods for working with IntNames
    /// </summary>
    public static class IntNameExtensions
    {
        /// <summary>
        /// Converts a string to an IntName
        /// </summary>
        public static IntName ToIntName(this string text)
        {
            return IntName.FromString(text);
        }

        /// <summary>
        /// Converts a string to a case-insensitive IntName
        /// </summary>
        public static IntName ToIntNameIgnoreCase(this string text)
        {
            return IntName.FromString(text, caseSensitive: false);
        }

        /// <summary>
        /// Checks if an IntName matches a string (fast comparison)
        /// </summary>
        public static bool EqualsString(this IntName intName, string text)
        {
            return intName == IntName.FromString(text);
        }
    }
}
