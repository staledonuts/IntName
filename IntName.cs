using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System;
using System.Threading;
namespace DonutPackage.Utils;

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
    /// Compares by registration order (insertion order into the table), not alphabetically.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CompareTo(IntName other)
    {
        return _index.CompareTo(other._index);
    }

    public override bool Equals(object? obj)
    {
        return obj is IntName other && Equals(other);
    }

    public override int GetHashCode()
    {
        return _index;
    }

    // Convenience Operators 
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

    public static bool operator <=(IntName left, IntName right)
    {
        return left.CompareTo(right) <= 0;
    }

    public static bool operator >=(IntName left, IntName right)
    {
        return left.CompareTo(right) >= 0;
    }

    public static void PrintValues()
    {
        IntNameTable.PrintValues();
    }

    public static implicit operator IntName(string text)
    {
        return FromString(text);
    }

    public static explicit operator string(IntName intName)
    {
        return intName.ToString();
    }
}

/// <summary>
/// Internal string table that manages the global string registry for IntNames.
/// </summary>
internal static class IntNameTable
{
    private static readonly ConcurrentDictionary<string, int> _stringToIndex = new();
    private static volatile string[] _indexToString = new string[64];
    private static int _nextIndex = 0;
    private static readonly object _writeLock = new object();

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
            return existingIndex;

        lock (_writeLock)
        {
            if (_stringToIndex.TryGetValue(text, out existingIndex))
                return existingIndex;

            int newIndex = ++_nextIndex;

            var currentTable = _indexToString;
            if (newIndex >= currentTable.Length)
            {
                var newArray = new string[Math.Max(currentTable.Length * 2, newIndex + 1)];
                Array.Copy(currentTable, newArray, currentTable.Length);
                newArray[newIndex] = text;
                _indexToString = newArray;
            }
            else
            {
                Volatile.Write(ref _indexToString[newIndex], text);
            }

            _stringToIndex.TryAdd(text, newIndex);
            return newIndex;
        }
    }
    public static void PrintValues()
    {
        foreach (KeyValuePair<string, int> pair in _stringToIndex)
        {
            Console.WriteLine(pair.Key);
        }
    }

    /// <summary>
    /// Gets the string for the given index
    /// </summary>
    internal static string GetString(int index)
    {
        var table = _indexToString;
        return (uint)index < (uint)table.Length ? table[index] ?? string.Empty : string.Empty;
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
