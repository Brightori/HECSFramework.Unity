using System.Collections.Generic;
using System.Linq;
using HECSFramework.Core;
using NUnit.Framework;

public class HECSListTests
{
    private static HECSList<int> ListOf(params int[] values)
    {
        var list = new HECSList<int>();

        foreach (var value in values)
            list.Add(value);

        return list;
    }

    public class Item
    {
        public int Id;
    }

    public class IgnoreCase : EqualityComparer<string>
    {
        public override bool Equals(string x, string y) => string.Equals(x, y, System.StringComparison.OrdinalIgnoreCase);
        public override int GetHashCode(string obj) => obj.ToLowerInvariant().GetHashCode();
    }

    [Test]
    public void NewListIsEmpty()
    {
        var list = new HECSList<int>();

        Assert.AreEqual(0, list.Count);
        Assert.AreEqual(0, list.ToArray().Length);
        Assert.AreEqual(-1, list.IndexOf(0));
        Assert.IsFalse(list.Contains(0));
    }

    [Test]
    public void ConstructorWithCapacityAllocatesData()
    {
        var list = new HECSList<int>(10);

        Assert.AreEqual(0, list.Count);
        Assert.AreEqual(10, list.Data.Length);
    }

    [Test]
    public void ConstructorWithArrayWrapsItAndStartsEmpty()
    {
        var array = new[] { 7, 8, 9 };
        var list = new HECSList<int>(array);

        Assert.AreEqual(0, list.Count);
        Assert.AreSame(array, list.Data);

        list.Add(1);

        Assert.AreEqual(1, array[0]);
    }

    [Test]
    public void CopyConstructorCopiesItemsIntoOwnData()
    {
        var source = ListOf(1, 2, 3);
        var copy = new HECSList<int>(source);

        Assert.AreEqual(new[] { 1, 2, 3 }, copy.ToArray());
        Assert.AreNotSame(source.Data, copy.Data);

        copy[0] = 100;
        source.Add(4);

        Assert.AreEqual(1, source[0]);
        Assert.AreEqual(3, copy.Count);
    }

    [Test]
    public void CopyConstructorKeepsComparer()
    {
        var source = new HECSList<string> { Comparer = new IgnoreCase() };
        source.Add("Bone");
        var copy = new HECSList<string>(source);

        Assert.IsTrue(copy.Contains("BONE"));
    }

    [Test]
    public void AddReturnsIndexAndIncreasesCount()
    {
        var list = new HECSList<int>();

        Assert.AreEqual(0, list.Add(10));
        Assert.AreEqual(1, list.Add(20));
        Assert.AreEqual(2, list.Count);
        Assert.AreEqual(10, list[0]);
        Assert.AreEqual(20, list[1]);
    }

    [Test]
    public void AddGrowsPastCapacityAndKeepsItems()
    {
        var list = new HECSList<int>(2);

        for (int i = 0; i < 100; i++)
            list.Add(i);

        Assert.AreEqual(100, list.Count);
        Assert.AreEqual(Enumerable.Range(0, 100).ToArray(), list.ToArray());
        Assert.Greater(list.Data.Length, list.Count);
    }

    [Test]
    public void AddWithCapacityOne()
    {
        var list = new HECSList<int>(1);

        list.Add(1);
        list.Add(2);

        Assert.AreEqual(new[] { 1, 2 }, list.ToArray());
    }

    [Test]
    public void AddWithCapacityZero()
    {
        var list = new HECSList<int>(0);

        Assert.DoesNotThrow(() => list.Add(1));
        Assert.AreEqual(new[] { 1 }, list.ToArray());
    }

    [Test]
    public void AddToEmptyWrappedArray()
    {
        var list = new HECSList<int>(new int[0]);

        Assert.DoesNotThrow(() => list.Add(1));
        Assert.AreEqual(new[] { 1 }, list.ToArray());
    }

    [Test]
    public void AddKeepsNullAndDuplicates()
    {
        var item = new Item();
        var list = new HECSList<Item>();

        list.Add(item);
        list.Add(null);
        list.Add(item);

        Assert.AreEqual(3, list.Count);
        Assert.AreSame(item, list[0]);
        Assert.IsNull(list[1]);
        Assert.AreSame(item, list[2]);
    }

    [Test]
    public void AddAfterAddToIndexAtLastSlot()
    {
        var list = new HECSList<int>(4);
        list.AddToIndex(1, 3);

        Assert.DoesNotThrow(() => list.Add(2));
        Assert.AreEqual(new[] { 0, 0, 0, 1, 2 }, list.ToArray());
    }

    [Test]
    public void AddAfterAddListRangeFillsCapacity()
    {
        var list = new HECSList<int>(4);
        list.AddListRange(ListOf(1, 2, 3, 4));

        Assert.DoesNotThrow(() => list.Add(5));
        Assert.AreEqual(new[] { 1, 2, 3, 4, 5 }, list.ToArray());
    }

    [Test]
    public void IndexerReturnsRefToItem()
    {
        var list = ListOf(1, 2);

        list[1] = 5;
        ref var first = ref list[0];
        first += 10;

        Assert.AreEqual(new[] { 11, 5 }, list.ToArray());
    }

    [Test]
    public void AddToIndexBelowCountOverwrites()
    {
        var list = ListOf(1, 2, 3);

        Assert.AreEqual(1, list.AddToIndex(9, 1));
        Assert.AreEqual(new[] { 1, 9, 3 }, list.ToArray());
    }

    [Test]
    public void AddToIndexPastCountExtendsWithDefaults()
    {
        var list = ListOf(1);

        list.AddToIndex(5, 3);

        Assert.AreEqual(new[] { 1, 0, 0, 5 }, list.ToArray());
    }

    [Test]
    public void AddToIndexPastCapacityGrows()
    {
        var list = ListOf(1);

        list.AddToIndex(7, 20);

        Assert.AreEqual(21, list.Count);
        Assert.AreEqual(1, list[0]);
        Assert.AreEqual(7, list[20]);
        list.Add(8);
        Assert.AreEqual(8, list[21]);
    }

    [Test]
    public void AddListRangeAppendsInOrder()
    {
        var list = ListOf(1, 2);

        list.AddListRange(ListOf(3, 4, 5));

        Assert.AreEqual(new[] { 1, 2, 3, 4, 5 }, list.ToArray());
    }

    [Test]
    public void AddListRangeGrowsPastCapacity()
    {
        var list = new HECSList<int>(2);
        var other = new HECSList<int>();

        for (int i = 0; i < 50; i++)
            other.Add(i);

        list.AddListRange(other);

        Assert.AreEqual(Enumerable.Range(0, 50).ToArray(), list.ToArray());
    }

    [Test]
    public void AddListRangeWithCapacityZero()
    {
        var list = new HECSList<int>(0);

        list.AddListRange(ListOf(1, 2, 3));
        list.Add(4);

        Assert.AreEqual(new[] { 1, 2, 3, 4 }, list.ToArray());
    }

    [Test]
    public void AddToIndexZeroWithCapacityZero()
    {
        var list = new HECSList<int>(0);

        list.AddToIndex(1, 0);
        list.Add(2);

        Assert.AreEqual(new[] { 1, 2 }, list.ToArray());
    }

    [Test]
    public void AddListRangeOfEmptyChangesNothing()
    {
        var list = ListOf(1, 2);

        list.AddListRange(new HECSList<int>());

        Assert.AreEqual(new[] { 1, 2 }, list.ToArray());
    }

    [Test]
    public void AddListRangeOfItselfDoublesItems()
    {
        var list = ListOf(1, 2, 3);

        list.AddListRange(list);

        Assert.AreEqual(new[] { 1, 2, 3, 1, 2, 3 }, list.ToArray());
    }

    [Test]
    public void AddListRangeLeavesSourceIntact()
    {
        var other = ListOf(3, 4);
        var list = ListOf(1);

        list.AddListRange(other);
        list[1] = 30;

        Assert.AreEqual(new[] { 3, 4 }, other.ToArray());
    }

    [Test]
    public void ContainsFindsOnlyItemsWithinCount()
    {
        var list = ListOf(1, 2, 3);
        list.RemoveAt(2);

        Assert.IsTrue(list.Contains(1));
        Assert.IsTrue(list.Contains(2));
        Assert.IsFalse(list.Contains(3));
        Assert.IsFalse(list.Contains(42));
    }

    [Test]
    public void ContainsAndIndexOfHandleNull()
    {
        var list = new HECSList<Item>();

        Assert.IsFalse(list.Contains(null));
        Assert.AreEqual(-1, list.IndexOf(null));

        list.Add(new Item());
        list.Add(null);

        Assert.IsTrue(list.Contains(null));
        Assert.AreEqual(1, list.IndexOf(null));
    }

    [Test]
    public void ContainsAndIndexOfUseComparer()
    {
        var list = new HECSList<string> { Comparer = new IgnoreCase() };
        list.Add("Skull");
        list.Add("Bone");

        Assert.IsTrue(list.Contains("BONE"));
        Assert.AreEqual(1, list.IndexOf("bone"));
        Assert.IsTrue(list.Remove("SKULL"));
        Assert.AreEqual(new[] { "Bone" }, list.ToArray());
    }

    [Test]
    public void IndexOfReturnsFirstOccurrence()
    {
        var list = ListOf(5, 7, 5, 7);

        Assert.AreEqual(0, list.IndexOf(5));
        Assert.AreEqual(1, list.IndexOf(7));
        Assert.AreEqual(-1, list.IndexOf(9));
    }

    [Test]
    public void IndexOfUsesReferenceEqualityForClasses()
    {
        var list = new HECSList<Item>();
        var a = new Item { Id = 1 };
        var b = new Item { Id = 1 };
        list.Add(a);

        Assert.AreEqual(0, list.IndexOf(a));
        Assert.AreEqual(-1, list.IndexOf(b));
    }

    [Test]
    public void RemoveDeletesFirstOccurrenceAndKeepsOrder()
    {
        var list = ListOf(1, 2, 3, 2, 4);

        Assert.IsTrue(list.Remove(2));
        Assert.AreEqual(new[] { 1, 3, 2, 4 }, list.ToArray());
    }

    [Test]
    public void RemoveMissingReturnsFalse()
    {
        var list = ListOf(1, 2);

        Assert.IsFalse(list.Remove(9));
        Assert.AreEqual(new[] { 1, 2 }, list.ToArray());
    }

    [Test]
    public void RemoveFromEmptyReturnsFalse()
    {
        var list = new HECSList<int>();

        Assert.IsFalse(list.Remove(0));
        Assert.AreEqual(0, list.Count);
    }

    [Test]
    public void RemoveOnlyItem()
    {
        var list = new HECSList<Item>();
        list.Add(new Item());

        Assert.IsTrue(list.Remove(list[0]));
        Assert.AreEqual(0, list.Count);
        Assert.IsNull(list.Data[0]);
    }

    [Test]
    public void RemoveNull()
    {
        var item = new Item();
        var list = new HECSList<Item>();
        list.Add(null);
        list.Add(item);

        Assert.IsTrue(list.Remove(null));
        Assert.AreEqual(new[] { item }, list.ToArray());
    }

    [Test]
    public void RemoveAtShiftsTailAndClearsFreedSlot()
    {
        var a = new Item { Id = 1 };
        var b = new Item { Id = 2 };
        var c = new Item { Id = 3 };
        var list = new HECSList<Item>();
        list.Add(a);
        list.Add(b);
        list.Add(c);

        list.RemoveAt(0);

        Assert.AreEqual(new[] { b, c }, list.ToArray());
        Assert.IsNull(list.Data[2]);
    }

    [Test]
    public void RemoveAtLastIndex()
    {
        var list = ListOf(1, 2, 3);

        list.RemoveAt(2);

        Assert.AreEqual(new[] { 1, 2 }, list.ToArray());
    }

    [Test]
    public void RemoveAtOnlyItem()
    {
        var list = ListOf(1);

        list.RemoveAt(0);

        Assert.AreEqual(0, list.Count);
    }

    [Test]
    public void RemoveAtPastCountLeavesListIntact()
    {
        var list = ListOf(1, 2);

        try { list.RemoveAt(5); } catch { }

        Assert.AreEqual(new[] { 1, 2 }, list.ToArray());
    }

    [Test]
    public void RemoveAtOnEmptyKeepsCountZero()
    {
        var list = new HECSList<int>();

        try { list.RemoveAt(0); } catch { }

        Assert.AreEqual(0, list.Count);
    }

    [Test]
    public void RemoveAtSwapMovesLastIntoGap()
    {
        var list = ListOf(1, 2, 3, 4);

        Assert.IsTrue(list.RemoveAtSwap(1));
        Assert.AreEqual(new[] { 1, 4, 3 }, list.ToArray());
    }

    [Test]
    public void RemoveAtSwapClearsFreedSlot()
    {
        var list = new HECSList<Item>();
        list.Add(new Item());
        list.Add(new Item());

        list.RemoveAtSwap(0);

        Assert.AreEqual(1, list.Count);
        Assert.IsNull(list.Data[1]);
    }

    [Test]
    public void RemoveAtSwapLastIndexOfMany()
    {
        var list = ListOf(1, 2, 3);

        Assert.IsTrue(list.RemoveAtSwap(2));
        Assert.AreEqual(new[] { 1, 2 }, list.ToArray());
    }

    [Test]
    public void RemoveAtSwapOnlyItemRemovesIt()
    {
        var list = new HECSList<Item>();
        list.Add(new Item());

        list.RemoveAtSwap(0);

        Assert.AreEqual(0, list.Count);
        Assert.IsNull(list.Data[0]);
    }

    [Test]
    public void RemoveAtSwapOnlyItemReturnsTrue()
    {
        var list = ListOf(1);

        Assert.IsTrue(list.RemoveAtSwap(0));
    }

    [Test]
    public void RemoveAtSwapNegativeIndexReturnsFalse()
    {
        var list = ListOf(1, 2);

        Assert.IsFalse(list.RemoveAtSwap(-1));
        Assert.AreEqual(new[] { 1, 2 }, list.ToArray());
    }

    [Test]
    public void RemoveAtSwapOnEmptyKeepsCountZero()
    {
        var list = new HECSList<int>();

        try { list.RemoveAtSwap(0); } catch { }

        Assert.AreEqual(0, list.Count);
    }

    [Test]
    public void RemoveAtSwapPastCountLeavesListIntact()
    {
        var list = ListOf(1, 2);

        try { list.RemoveAtSwap(2); } catch { }

        Assert.AreEqual(new[] { 1, 2 }, list.ToArray());
    }

    [Test]
    public void RemoveAtSwapUntilEmpty()
    {
        var list = ListOf(1, 2, 3, 4, 5);

        while (list.Count > 0)
            list.RemoveAtSwap(0);

        Assert.AreEqual(0, list.Count);
        Assert.AreEqual(new int[5], list.Data.Take(5).ToArray());
    }

    [Test]
    public void RemoveSwapDeletesFirstOccurrence()
    {
        var list = ListOf(1, 2, 3, 2, 4);

        Assert.IsTrue(list.RemoveSwap(2));
        Assert.AreEqual(new[] { 1, 4, 3, 2 }, list.ToArray());
    }

    [Test]
    public void RemoveSwapMissingReturnsFalse()
    {
        var list = ListOf(1, 2);

        Assert.IsFalse(list.RemoveSwap(9));
        Assert.AreEqual(new[] { 1, 2 }, list.ToArray());
    }

    [Test]
    public void RemoveSwapFromEmptyReturnsFalse()
    {
        var list = new HECSList<int>();

        Assert.IsFalse(list.RemoveSwap(0));
        Assert.AreEqual(0, list.Count);
    }

    [Test]
    public void RemoveSwapOnlyItemReturnsTrue()
    {
        var item = new Item();
        var list = new HECSList<Item>();
        list.Add(item);

        Assert.IsTrue(list.RemoveSwap(item));
        Assert.AreEqual(0, list.Count);
    }

    [Test]
    public void RemoveAtSwapOutGivesItemMovedIntoIndex()
    {
        var list = ListOf(1, 2, 3, 4);

        Assert.IsTrue(list.RemoveAtSwap(0, out var moved));
        Assert.AreEqual(4, moved);
        Assert.AreEqual(new[] { 4, 2, 3 }, list.ToArray());
    }

    [Test]
    public void RemoveAtSwapOutClearsFreedSlot()
    {
        var list = new HECSList<Item>();
        list.Add(new Item());
        list.Add(new Item());

        list.RemoveAtSwap(0, out _);

        Assert.AreEqual(1, list.Count);
        Assert.IsNull(list.Data[1]);
    }

    [Test]
    public void RemoveAtSwapOutOnlyItemRemovesIt()
    {
        var list = new HECSList<Item>();
        list.Add(new Item());

        list.RemoveAtSwap(0, out var moved);

        Assert.AreEqual(0, list.Count);
        Assert.IsNull(moved);
        Assert.IsNull(list.Data[0]);
    }

    [Test]
    public void RemoveAtSwapOutNegativeIndexLeavesListIntact()
    {
        var list = ListOf(1, 2);

        try { list.RemoveAtSwap(-1, out _); } catch { }

        Assert.AreEqual(new[] { 1, 2 }, list.ToArray());
    }

    [Test]
    public void RemoveAtSwapOutOnEmptyKeepsCountZero()
    {
        var list = new HECSList<int>();

        try { list.RemoveAtSwap(0, out _); } catch { }

        Assert.AreEqual(0, list.Count);
    }

    [Test]
    public void SwapExchangesItems()
    {
        var list = ListOf(1, 2, 3);

        list.Swap(0, 2);

        Assert.AreEqual(new[] { 3, 2, 1 }, list.ToArray());
    }

    [Test]
    public void SortOrdersOnlyItemsWithinCount()
    {
        var list = new HECSList<int>(8);
        list.Add(5);
        list.Add(1);
        list.Add(3);
        list.Data[5] = -1;

        list.Sort((x, y) => x.CompareTo(y));

        Assert.AreEqual(new[] { 1, 3, 5 }, list.ToArray());
        Assert.AreEqual(-1, list.Data[5]);
    }

    [Test]
    public void SortByCustomComparison()
    {
        var list = ListOf(2, 9, 4);

        list.Sort((x, y) => y.CompareTo(x));

        Assert.AreEqual(new[] { 9, 4, 2 }, list.ToArray());
    }

    [Test]
    public void SortEmptyAndSingle()
    {
        var empty = new HECSList<int>();
        var single = ListOf(7);

        empty.Sort((x, y) => x.CompareTo(y));
        single.Sort((x, y) => x.CompareTo(y));

        Assert.AreEqual(0, empty.Count);
        Assert.AreEqual(new[] { 7 }, single.ToArray());
    }

    [Test]
    public void ClearEmptiesListAndReleasesItems()
    {
        var list = new HECSList<Item>();
        list.Add(new Item());
        list.Add(new Item());

        list.Clear();

        Assert.AreEqual(0, list.Count);
        Assert.IsNull(list.Data[0]);
        Assert.IsNull(list.Data[1]);
    }

    [Test]
    public void ClearEmptyList()
    {
        var list = new HECSList<int>();

        list.Clear();

        Assert.AreEqual(0, list.Count);
    }

    [Test]
    public void ListIsUsableAfterClear()
    {
        var list = ListOf(1, 2, 3);

        list.Clear();
        list.Add(4);

        Assert.AreEqual(new[] { 4 }, list.ToArray());
        Assert.IsFalse(list.Contains(1));
    }

    [Test]
    public void ClearFastResetsCountAndKeepsData()
    {
        var item = new Item();
        var list = new HECSList<Item>();
        list.Add(item);

        list.ClearFast();

        Assert.AreEqual(0, list.Count);
        Assert.AreSame(item, list.Data[0]);
        Assert.IsFalse(list.Contains(item));

        var other = new Item();
        list.Add(other);
        Assert.AreEqual(new[] { other }, list.ToArray());
    }

    [Test]
    public void ToArrayReturnsIndependentCopy()
    {
        var list = ListOf(1, 2, 3);

        var array = list.ToArray();
        array[0] = 100;

        Assert.AreEqual(1, list[0]);
        Assert.AreNotSame(list.Data, array);
        Assert.AreEqual(3, array.Length);
    }

    [Test]
    public void ForeachVisitsItemsInOrder()
    {
        var list = ListOf(3, 1, 2);
        var visited = new List<int>();

        foreach (var value in list)
            visited.Add(value);

        Assert.AreEqual(new[] { 3, 1, 2 }, visited);
    }

    [Test]
    public void ForeachOnEmptyVisitsNothing()
    {
        var visited = 0;

        foreach (var _ in new HECSList<int>())
            visited++;

        Assert.AreEqual(0, visited);
    }

    [Test]
    public void ForeachStopsAtCount()
    {
        var list = new HECSList<int>(8);
        list.Add(1);
        list.Add(2);
        list.Data[2] = 3;
        var visited = new List<int>();

        foreach (var value in list)
            visited.Add(value);

        Assert.AreEqual(new[] { 1, 2 }, visited);
    }

    [Test]
    public void EnumeratesAsIEnumerable()
    {
        IEnumerable<int> list = ListOf(1, 2, 3);

        Assert.AreEqual(6, list.Sum());
        Assert.AreEqual(new[] { 1, 2, 3 }, list.ToArray());
    }

    [Test]
    public void EnumeratorResetStartsOver()
    {
        var enumerator = ListOf(1, 2).GetEnumerator();

        enumerator.MoveNext();
        enumerator.MoveNext();
        enumerator.Reset();

        Assert.IsTrue(enumerator.MoveNext());
        Assert.AreEqual(1, enumerator.Current);
    }

    [Test]
    public void ForeachSeesItemsAddedDuringEnumeration()
    {
        var list = ListOf(1, 2);
        var visited = new List<int>();

        foreach (var value in list)
        {
            visited.Add(value);

            if (value == 1)
                list.Add(3);
        }

        Assert.AreEqual(new[] { 1, 2, 3 }, visited);
    }

    [Test]
    public void ForeachAfterRemoveSkipsRemoved()
    {
        var list = ListOf(1, 2, 3);
        list.Remove(2);
        var visited = new List<int>();

        foreach (var value in list)
            visited.Add(value);

        Assert.AreEqual(new[] { 1, 3 }, visited);
    }
}
