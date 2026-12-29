using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CloudLink.Core;

namespace CloudLink.Tests;

/// <summary>
/// The In progress and Problems views of the file list are kept up to date in place while files move on, so
/// that the list keeps the rows that stay (and their selection and focus) instead of starting again.
/// </summary>
public sealed class ListUpdateTests
{
    sealed record Row(string Name)
    {
        public override string ToString() => Name;
    }

    static readonly Row[] All = Enumerable.Range(0, 10).Select(i => new Row("r" + i)).ToArray();

    static Row[] Pick(params int[] indexes) => indexes.Select(i => All[i]).ToArray();

    /// <summary>Runs Match and returns what the list control would have been told, one line per change.</summary>
    static List<string> Changes(ObservableCollection<Row> shown, Row[] wanted)
    {
        var changes = new List<string>();
        shown.CollectionChanged += (_, e) => changes.Add(e.Action switch
        {
            NotifyCollectionChangedAction.Add => $"+{e.NewItems![0]}@{e.NewStartingIndex}",
            NotifyCollectionChangedAction.Remove => $"-{e.OldItems![0]}@{e.OldStartingIndex}",
            _ => e.Action.ToString(),
        });
        ListUpdate.Match(shown, wanted);
        return changes;
    }

    [Fact]
    public void Rows_that_stay_are_not_touched_and_only_the_others_change()
    {
        // In progress: r1 and r3 finished, r6 and r7 started; r2 and r5 still downloading.
        var shown = new ObservableCollection<Row>(Pick(1, 2, 3, 5));
        var kept = new[] { shown[1], shown[3] };

        var changes = Changes(shown, Pick(2, 5, 6, 7));

        Assert.Equal(Pick(2, 5, 6, 7), shown);
        Assert.Same(kept[0], shown[0]);
        Assert.Same(kept[1], shown[1]);
        Assert.Equal(["-r3@2", "-r1@0", "+r6@2", "+r7@3"], changes);
    }

    [Fact]
    public void New_rows_go_in_at_their_place_in_the_list()
    {
        // Problems: r4 and r8 failed since the last look, between and after the ones already shown.
        var shown = new ObservableCollection<Row>(Pick(2, 6));

        var changes = Changes(shown, Pick(0, 2, 4, 6, 8));

        Assert.Equal(Pick(0, 2, 4, 6, 8), shown);
        Assert.Equal(["+r0@0", "+r4@2", "+r8@4"], changes);
    }

    [Fact]
    public void Nothing_changes_when_nothing_moved_on()
    {
        var shown = new ObservableCollection<Row>(Pick(1, 4, 9));
        Assert.Empty(Changes(shown, Pick(1, 4, 9)));
        Assert.Equal(Pick(1, 4, 9), shown);
    }

    [Fact]
    public void Emptying_and_filling_work_both_ways()
    {
        var shown = new ObservableCollection<Row>(Pick(3, 5));
        Assert.Equal(["-r5@1", "-r3@0"], Changes(shown, []));
        Assert.Empty(shown);

        Assert.Equal(["+r7@0", "+r8@1"], Changes(shown, Pick(7, 8)));
        Assert.Equal(Pick(7, 8), shown);
    }

    [Fact]
    public void Rows_in_another_order_are_listed_again_from_the_start()
    {
        var shown = new ObservableCollection<Row>(Pick(5, 1, 3));

        var changes = Changes(shown, Pick(1, 3, 5, 6));

        Assert.Equal(Pick(1, 3, 5, 6), shown);
        Assert.Equal("Reset", changes[0]);
    }

    [Fact]
    public void Rows_are_told_apart_by_identity_not_by_equal_values()
    {
        // Two rows with equal contents are still two rows (records compare by value).
        var twin = new Row("r1");
        var shown = new ObservableCollection<Row>([All[1]]);

        ListUpdate.Match(shown, [twin, All[2]]);

        Assert.Equal(2, shown.Count);
        Assert.Same(twin, shown[0]);
        Assert.Same(All[2], shown[1]);
    }
}
