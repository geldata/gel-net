using System.Diagnostics.CodeAnalysis;

namespace Gel.DataTypes;

/// <summary>
///     Represents the <see href="https://www.geldata.com/docs/stdlib/range">Range</see> type in Gel.
/// </summary>
/// <typeparam name="T">The inner type of the range.</typeparam>
public readonly struct Range<T> : IEquatable<Range<T>>
    where T : struct
{
    /// <summary>
    ///     Gets the lower bound of the range.
    /// </summary>
    public T? Lower { get; init; }

    /// <summary>
    ///     Gets the upper bound of the range.
    /// </summary>
    public T? Upper { get; init; }

    /// <summary>
    ///     Gets whether or not the lower bound is included.
    /// </summary>
    public bool IncludeLower { get; init; }

    /// <summary>
    ///     Gets whether or not the upper bound is included.
    /// </summary>
    public bool IncludeUpper { get; init; }

    /// <summary>
    ///     Gets whether or not the range is empty.
    /// </summary>
    public bool IsEmpty { get; }

    /// <summary>
    ///     Constructs a new range type.
    /// </summary>
    /// <param name="lower">The lower bound of the range.</param>
    /// <param name="upper">The upper bound of the range.</param>
    /// <param name="includeLower">Whether or not to include the lower bound.</param>
    /// <param name="includeUpper">Whether or not to include the upper bound.</param>
    public Range(T? lower, T? upper, bool includeLower = true, bool includeUpper = false)
    {
        Lower = lower;
        Upper = upper;
        IncludeLower = includeLower;
        IncludeUpper = includeUpper;
        IsEmpty = (!lower.HasValue && !upper.HasValue) ||
                  (lower.HasValue && upper.HasValue && lower.Value.Equals(upper.Value));
    }

    /// <summary>
    ///     Gets an empty range.
    /// </summary>
    /// <returns>An empty range.</returns>
    public static Range<T> Empty()
        => new(null, null);

    /// <inheritdoc />
    public override bool Equals([NotNullWhen(true)] object? obj)
        => obj is Range<T> rng && Equals(rng);

    /// <inheritdoc />
    public bool Equals(Range<T> rng)
    {
        // Since empty ranges contain no values, they are all considered to be
        // equal to each other (as long as the types are compatible):
        if (rng.IsEmpty && IsEmpty)
            return true;

        // An empty range is never equal to a non-empty one, even if their bounds match.
        // IsEmpty is only ever assigned by the constructor, so this also covers
        // default(Range<T>): it never runs the constructor, leaving IsEmpty false, which
        // makes it the unbounded range rather than Range<T>.Empty().
        if (rng.IsEmpty || IsEmpty)
            return false;

        return rng.IncludeLower == IncludeLower
               && rng.IncludeUpper == IncludeUpper
               && EqualityComparer<T?>.Default.Equals(rng.Lower, Lower)
               && EqualityComparer<T?>.Default.Equals(rng.Upper, Upper);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        // All empty ranges are equal, so they must share a hash code regardless of their bounds.
        if (IsEmpty)
            return 0;

        var hash = new HashCode();
        hash.Add(Lower);
        hash.Add(Upper);
        hash.Add(IncludeLower);
        hash.Add(IncludeUpper);
        return hash.ToHashCode();
    }

    /// <inheritdoc />
    public static bool operator ==(Range<T> left, Range<T> right) => left.Equals(right);

    /// <inheritdoc />
    public static bool operator !=(Range<T> left, Range<T> right) => !left.Equals(right);
}
