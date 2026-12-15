using Gel.DataTypes;
using Gel.Models.DataTypes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using DateTime = System.DateTime;
using System.Collections.Generic;
using System.Linq;

namespace Gel.Tests.Unit;

[TestClass]
public class RangeTests
{
    private static Range<int>[] InclusivityVariants()
        => new[]
        {
            new Range<int>(1, 2, true, false), // [1, 2)
            new Range<int>(1, 2, true, true), //  [1, 2]
            new Range<int>(1, 2, false, false), // (1, 2)
            new Range<int>(1, 2, false, true) //  (1, 2]
        };

    private static void AssertNotEqual<T>(Range<T> left, Range<T> right)
        where T : struct
    {
        Assert.IsFalse(left.Equals(right));
        Assert.IsFalse(left.Equals((object)right));
        Assert.IsFalse(right.Equals((object)left));
        Assert.IsFalse(left == right);
        Assert.IsTrue(left != right);
    }

    private static void AssertEqual<T>(Range<T> left, Range<T> right)
        where T : struct
    {
        Assert.IsTrue(left.Equals(right));
        Assert.IsTrue(left.Equals((object)right));
        Assert.IsTrue(right.Equals((object)left));
        Assert.IsTrue(left == right);
        Assert.IsFalse(left != right);
        Assert.AreEqual(left.GetHashCode(), right.GetHashCode());
    }

    [TestMethod]
    public void TestInclusivityIsPartOfEquality()
    {
        var variants = InclusivityVariants();

        for (var i = 0; i != variants.Length; i++)
        {
            AssertEqual(variants[i], variants[i]);

            for (var j = i + 1; j != variants.Length; j++)
                AssertNotEqual(variants[i], variants[j]);
        }
    }

    [TestMethod]
    public void TestInclusivityIsPartOfEqualityForTemporalBounds()
    {
        var lower = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var upper = new DateTime(2024, 1, 2, 0, 0, 0, DateTimeKind.Utc);

        var variants = new[]
        {
            new Range<DateTime>(lower, upper, true, false),
            new Range<DateTime>(lower, upper, true, true),
            new Range<DateTime>(lower, upper, false, false),
            new Range<DateTime>(lower, upper, false, true)
        };

        for (var i = 0; i != variants.Length; i++)
        for (var j = i + 1; j != variants.Length; j++)
            AssertNotEqual(variants[i], variants[j]);

        AssertEqual(new Range<DateTime>(lower, upper), new Range<DateTime>(lower, upper, true, false));
    }

    [TestMethod]
    public void TestUnboundedSides()
    {
        AssertNotEqual(new Range<int>(null, 2), new Range<int>(null, 2, false, false));
        AssertNotEqual(new Range<int>(1, null), new Range<int>(1, null, true, true));
        AssertNotEqual(new Range<int>(null, 2, true, true), new Range<int>(null, 2, false, true));

        AssertEqual(new Range<int>(null, 2), new Range<int>(null, 2, true, false));
        AssertEqual(new Range<int>(1, null), new Range<int>(1, null, true, false));
    }

    [TestMethod]
    public void TestDifferentBoundsAreNotEqual()
    {
        AssertNotEqual(new Range<int>(1, 2), new Range<int>(1, 3));
        AssertNotEqual(new Range<int>(1, 2), new Range<int>(0, 2));
    }

    [TestMethod]
    public void TestNotEqualToOtherTypes()
    {
        var range = new Range<int>(1, 2);

        Assert.IsFalse(range.Equals(null));
        Assert.IsFalse(range.Equals("not a range"));
        Assert.IsFalse(range.Equals(new Range<long>(1, 2)));
    }

    [TestMethod]
    public void TestEmptyRangesAreAllEqual()
    {
        var empties = new[]
        {
            Range<int>.Empty(),
            new Range<int>(1, 1),
            new Range<int>(1, 1, true, true),
            new Range<int>(1, 1, false, false),
            new Range<int>(null, null, false, false),
            new Range<int>(null, null, false, true)
        };

        foreach (var empty in empties)
        {
            Assert.IsTrue(empty.IsEmpty);

            foreach (var other in empties)
                AssertEqual(empty, other);
        }

        Assert.AreEqual(1, new HashSet<Range<int>>(empties).Count);
    }

    [TestMethod]
    public void TestEmptyRangeIsNotEqualToNonEmptyRange()
    {
        AssertNotEqual(Range<int>.Empty(), new Range<int>(1, 2));

        // same bounds, but the constructor classified the first as empty and the second as non-empty
        AssertNotEqual(new Range<int>(1, 1), new Range<int>(1, 2, true, true) {Upper = 1});
    }

    [TestMethod]
    public void TestInitAccessorsKeepIsEmptyClassification()
    {
        // The constructor classified this range as non-empty; mutating the bounds afterwards
        // does not reclassify it, so it must stay distinct from the empty range.
        var range = new Range<int>(1, 2, true, true) {Upper = 1};

        Assert.IsFalse(range.IsEmpty);
        AssertNotEqual(range, Range<int>.Empty());
        AssertNotEqual(range, new Range<int>(1, 1, true, true));
        AssertEqual(range, new Range<int>(1, 2, true, true) {Upper = 1});

        var set = new HashSet<Range<int>> {range, Range<int>.Empty()};
        Assert.AreEqual(2, set.Count);
    }

    [TestMethod]
    public void TestDefaultValue()
    {
        // default(Range<T>) never runs the constructor, so IsEmpty is false and it is the
        // unbounded range, not Range<T>.Empty().
        var range = default(Range<int>);

        Assert.IsFalse(range.IsEmpty);
        AssertEqual(range, default(Range<int>));
        AssertNotEqual(range, Range<int>.Empty());
        AssertNotEqual(range, new Range<int>(null, null, false, false));
        AssertEqual(range, new Range<int>(1, 2, false, false) {Lower = null, Upper = null});

        var set = new HashSet<Range<int>> {range, Range<int>.Empty()};
        Assert.AreEqual(2, set.Count);
    }

    [TestMethod]
    public void TestHashSetKeepsInclusivityVariants()
    {
        var variants = InclusivityVariants();

        var set = new HashSet<Range<int>>(variants);
        Assert.AreEqual(4, set.Count);

        // re-adding an equal range doesn't grow the set
        Assert.IsFalse(set.Add(new Range<int>(1, 2, true, false)));
        Assert.AreEqual(4, set.Count);
    }

    [TestMethod]
    public void TestMultiRangeKeepsInclusivityVariants()
    {
        var variants = InclusivityVariants();

        var multiRange = new MultiRange<int>(new HashSet<Range<int>>(variants));
        Assert.AreEqual(4, multiRange.Length);

        var set = multiRange.ToSet();
        Assert.AreEqual(4, set.Count);
        Assert.IsTrue(variants.All(set.Contains));
    }
}
