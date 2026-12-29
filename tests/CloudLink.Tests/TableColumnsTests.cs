using CloudLink.Core;

namespace CloudLink.Tests;

/// <summary>
/// The columns of the file list: the file name fills the room until someone drags its edge, a width someone
/// chose is never overwritten, widths are whole pixels, and a drag stops at the minimum and at the list's edge.
/// </summary>
public sealed class TableColumnsTests
{
    const int File = 0, Size = 1, Progress = 2, Status = 3;

    /// <summary>The columns the main window starts with, minimums as at Windows' usual text size.</summary>
    static TableColumns Columns() => new(
        new TableColumn(File, "File", 180, 180, fills: true),
        new TableColumn(Size, "Size", 90, 41, fills: false),
        new TableColumn(Progress, "Progress", 110, 70, fills: false),
        new TableColumn(Status, "Status", 280, 54, fills: false));

    static (double[] X, double[] W) Slots(TableColumns columns, double listWidth)
    {
        var x = new double[columns.Count];
        var w = new double[columns.Count];
        columns.Slots(listWidth, x, w);
        return (x, w);
    }

    [Fact]
    public void The_file_name_takes_the_room_the_others_leave_but_never_less_than_180()
    {
        var columns = Columns();

        var (x, w) = Slots(columns, 1000);
        Assert.Equal([464, 90, 110, 280], w);
        Assert.Equal([0, 464, 554, 664], x);

        // The window made wider and narrower: the file name follows it, down to its minimum.
        Assert.Equal(614, columns.WidthOf(File, 1150));
        Assert.Equal(180, columns.WidthOf(File, 600));
        Assert.Equal(180, Slots(columns, 600).X[Size]);
    }

    [Fact]
    public void Widths_are_whole_pixels_rounded_half_away_from_zero()
    {
        var columns = Columns();
        columns.Scale = 1.5;
        columns.Resize(Size, 41, 1000);   // 61.5 pixels

        var (x, w) = Slots(columns, 1000.5);

        Assert.Equal(62 / 1.5, w[Size], 9);
        foreach (double v in x.Concat(w)) Assert.Equal(Math.Round(v * 1.5), v * 1.5, 9);
        // The file name gets what the others leave at their usual widths, in whole pixels too:
        // 1000.5 - 90 - 110 - 280 - 56 = 464.5 DIPs, 696.75 pixels.
        Assert.Equal(697 / 1.5, w[File], 9);
    }

    [Fact]
    public void Dragging_an_edge_wider_moves_the_columns_right_of_it_and_the_file_name_keeps_filling()
    {
        // As in 1.5.1: the file name keeps the room the other columns leave at their usual widths, so Size's
        // edge moves with the pointer and Progress and Status move right. Before, the file name gave up what
        // Size gained: Size's edge stayed where it was and the line left of Size moved instead.
        var columns = Columns();

        columns.Resize(Size, 150, 1000);

        var (x, w) = Slots(columns, 1000);
        Assert.Equal([464, 150, 110, 280], w);
        Assert.Equal([0, 464, 614, 724], x);
        Assert.True(columns.ByKey(File).Fills);
        Assert.True(columns.ByKey(Size).SetByUser);
    }

    [Theory]
    [InlineData(File, 60, false)]
    [InlineData(File, -100, false)]
    [InlineData(Size, 60, false)]
    [InlineData(Size, -30, false)]
    [InlineData(Progress, 60, false)]
    [InlineData(Progress, -30, false)]
    [InlineData(Status, 40, false)]
    [InlineData(Status, -100, false)]
    [InlineData(Status, 40, true)]
    [InlineData(Size, 60, true)]
    public void The_dragged_edge_stays_under_the_pointer_whichever_column_it_belongs_to(int key, double dx, bool statusFirst)
    {
        var columns = Columns();
        if (statusFirst) columns.Move(columns.DisplayIndex(Status), 0);
        var (x0, w0) = Slots(columns, 1000);

        // What ColumnHeaderRow does while the edge is dragged: the width at the press, plus how far the pointer moved.
        columns.Resize(key, w0[key] + dx, 1000);

        var (x, w) = Slots(columns, 1000);
        Assert.Equal(x0[key] + w0[key] + dx, x[key] + w[key]);
        foreach (var c in columns.InOrder.Where(c => c.Key != key))
        {
            // Every other column keeps its width; those right of the edge move with it, as in 1.5.1 (and can
            // be pushed out of view at the right, as there), those left of it stay.
            Assert.Equal(w0[c.Key], w[c.Key]);
            bool right = columns.DisplayIndex(c.Key) > columns.DisplayIndex(key);
            Assert.Equal(right ? x0[c.Key] + dx : x0[c.Key], x[c.Key]);
        }
    }

    [Fact]
    public void A_drag_stops_at_the_columns_minimum_and_at_the_edge_of_the_list()
    {
        var columns = Columns();

        columns.Resize(Size, 0, 1000);
        Assert.Equal(41, columns.WidthOf(Size, 1000));
        columns.Resize(File, -50, 1000);
        Assert.Equal(180, columns.WidthOf(File, 1000));

        // Status starts at 180 + 41 + 110 = 331, so its edge can go no further than 1000 - 331.
        columns.Resize(Status, 20_000, 1000);
        Assert.Equal(669, columns.WidthOf(Status, 1000));
        Assert.Throws<ArgumentOutOfRangeException>(() => columns.Resize(Status, double.NaN, 1000));
    }

    [Fact]
    public void A_width_given_to_the_file_name_is_kept_when_the_window_changes_size()
    {
        // 1.5.1 set the file name's width again on every change of the list's size, losing a dragged width.
        var columns = Columns();
        columns.Resize(File, 250, 1000);

        Assert.False(columns.ByKey(File).Fills);
        Assert.Equal(250, columns.WidthOf(File, 1150));
        Assert.Equal(250, columns.WidthOf(File, 1000));
        Assert.Equal(250, columns.WidthOf(File, 600));
    }

    [Fact]
    public void Fitting_to_the_text_size_keeps_a_width_someone_chose()
    {
        var columns = Columns();
        columns.Resize(Size, 50, 1000);

        // Larger text: Progress (never resized) takes the new width, Size keeps 50 but is laid out at its
        // new minimum while its heading would not fit; at the usual size again it is back at 50.
        columns.Fit(Progress, 140, 95);
        columns.Fit(Size, 155, 64);
        Assert.Equal(140, columns.WidthOf(Progress, 1000));
        Assert.Equal(64, columns.WidthOf(Size, 1000));
        Assert.Equal(50, columns.ByKey(Size).Width);
        // The file name gives up the room the larger text needs at the usual widths.
        Assert.Equal(1000 - 155 - 140 - 280 - 56, columns.WidthOf(File, 1000));

        columns.Fit(Progress, 110, 70);
        columns.Fit(Size, 90, 41);
        Assert.Equal(110, columns.WidthOf(Progress, 1000));
        Assert.Equal(50, columns.WidthOf(Size, 1000));
    }

    [Fact]
    public void A_column_moves_with_its_width_and_the_cells_follow_its_place()
    {
        var columns = Columns();
        bool? reordered = null;
        columns.Changed += r => reordered = r;

        columns.Move(columns.DisplayIndex(Status), 0);

        Assert.True(reordered);
        Assert.Equal([Status, File, Size, Progress], columns.InOrder.Select(c => c.Key));
        Assert.Equal(0, columns.DisplayIndex(Status));
        var (x, w) = Slots(columns, 1000);
        Assert.Equal(0, x[Status]);
        Assert.Equal(280, x[File]);
        Assert.Equal(464, w[File]);

        // Out of range or onto itself: nothing happens.
        int version = columns.Version;
        columns.Move(1, 1);
        columns.Move(0, 4);
        Assert.Equal(version, columns.Version);
    }

    [Fact]
    public void Fill_puts_the_file_name_back_to_taking_the_room()
    {
        var columns = Columns();
        columns.Resize(File, 250, 1000);

        columns.Fill(File);

        Assert.True(columns.ByKey(File).Fills);
        Assert.False(columns.ByKey(File).SetByUser);
        Assert.Equal(464, columns.WidthOf(File, 1000));
    }

    [Fact]
    public void A_double_click_fits_a_column_and_puts_the_file_name_back_to_filling()
    {
        var columns = Columns();
        columns.Resize(File, 250, 1000);

        columns.AutoFit(Size, 71.2, 1000);   // what the heading and the rows on screen need
        columns.AutoFit(File, 300, 1000);

        Assert.Equal(72, columns.WidthOf(Size, 1000));
        Assert.True(columns.ByKey(Size).SetByUser);
        Assert.True(columns.ByKey(File).Fills);
        // The room the other columns leave at their usual widths, as 1.5.1 gave the file name.
        Assert.Equal(1000 - 90 - 110 - 280 - 56, columns.WidthOf(File, 1000));
    }

    [Fact]
    public void Restore_undoes_a_resize_and_a_move_as_Escape_does()
    {
        var columns = Columns();
        columns.Resize(Size, 120, 1000);
        var before = columns.Snapshot();

        columns.Resize(Size, 200, 1000);
        columns.Resize(File, 300, 1000);
        columns.Move(3, 0);
        bool? reordered = null;
        columns.Changed += r => reordered = r;
        columns.Restore(before);

        Assert.True(reordered);
        Assert.Equal([File, Size, Progress, Status], columns.InOrder.Select(c => c.Key));
        Assert.Equal(120, columns.WidthOf(Size, 1000));
        Assert.True(columns.ByKey(File).Fills);
        Assert.False(columns.ByKey(File).SetByUser);
        Assert.True(columns.ByKey(Size).SetByUser);
    }

    [Fact]
    public void Restore_keeps_a_text_size_change_made_during_the_drag()
    {
        var columns = Columns();
        var before = columns.Snapshot();

        columns.Resize(Size, 200, 1000);
        columns.Fit(Progress, 140, 95);   // Windows' text size raised while the edge is held
        columns.Restore(before);

        Assert.Equal(90, columns.WidthOf(Size, 1000));
        Assert.Equal(140, columns.WidthOf(Progress, 1000));
        Assert.Equal(1000 - 90 - 140 - 280 - 56, columns.WidthOf(File, 1000));
    }

    [Fact]
    public void Every_change_is_announced_and_nothing_else_is()
    {
        var columns = Columns();
        int changes = 0;
        columns.Changed += _ => changes++;

        columns.Resize(Size, 120, 1000);
        columns.Resize(Size, 120, 1000);   // the same width again
        columns.Fit(Progress, 110, 70);    // what it already is
        columns.Fill(File);                // already filling
        columns.Scale = 1;                 // the same scale
        Assert.Equal(1, changes);

        columns.Scale = 1.25;
        columns.Fit(Progress, 130, 80);
        Assert.Equal(3, changes);
        Assert.Equal(3, columns.Version);
    }

    [Fact]
    public void Keys_must_number_the_columns_from_0()
    {
        Assert.Throws<ArgumentException>(() => new TableColumns(
            new TableColumn(0, "File", 180, 180, fills: true), new TableColumn(2, "Size", 90, 41, fills: false)));
    }
}
