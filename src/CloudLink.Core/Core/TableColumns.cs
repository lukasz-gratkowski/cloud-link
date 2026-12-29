namespace CloudLink.Core;

/// <summary>One column of the file list.</summary>
public sealed class TableColumn(int key, string header, double width, double minWidth, bool fills)
{
    /// <summary>Which cell of a row shows this column. The keys of a table run from 0 up, one for each column.</summary>
    public int Key { get; } = key;

    /// <summary>The heading.</summary>
    public string Header { get; } = header;

    /// <summary>The width in DIPs while the column does not fill.</summary>
    public double Width { get; internal set; } = width;

    /// <summary>
    /// The width the column has while nobody has chosen one: what it started with, or what
    /// <see cref="TableColumns.Fit"/> gave it for Windows' text size. A column that fills takes the room the
    /// others leave at these widths.
    /// </summary>
    public double UsualWidth { get; internal set; } = width;

    /// <summary>The least width the column is ever laid out at, so that its heading is never cut.</summary>
    public double MinWidth { get; internal set; } = minWidth;

    /// <summary>The column takes the room the others leave (the file name, until someone drags its edge).</summary>
    public bool Fills { get; internal set; } = fills;

    /// <summary>The column filled the room when the table was made.</summary>
    public bool FilledAtFirst { get; } = fills;

    /// <summary>Someone chose this width (dragged the column's edge, or a screen reader resized it).</summary>
    public bool SetByUser { get; internal set; }

    /// <summary>Names the heading for UI Automation (its AutomationId), the same in every language.</summary>
    public string Id { get; init; } = "";
}

/// <summary>
/// The columns of the file list, in the order they are shown, and the rules for their widths. The header and
/// every row are laid out from this one place, so a drag moves a heading and the cells under it together.
/// Nothing here is saved: every start begins with the same columns, as in 1.5.1.
/// </summary>
public sealed class TableColumns
{
    /// <summary>Room right of the last column, where 1.5.1's list kept its scroll bar.</summary>
    public const double Spare = 56;

    readonly List<TableColumn> _order;
    double _scale = 1;

    public TableColumns(params TableColumn[] columns)
    {
        _order = [.. columns];
        if (!_order.Select(c => c.Key).Order().SequenceEqual(Enumerable.Range(0, _order.Count)))
            throw new ArgumentException("The keys must run from 0 up, one for each column.", nameof(columns));
    }

    /// <summary>The columns from left to right.</summary>
    public IReadOnlyList<TableColumn> InOrder => _order;

    public int Count => _order.Count;

    /// <summary>Goes up with every change, so a row can tell whether it was laid out for the current columns.</summary>
    public int Version { get; private set; }

    /// <summary>Raised after every change; the argument is true when the order changed.</summary>
    public event Action<bool>? Changed;

    public TableColumn ByKey(int key) => _order.First(c => c.Key == key);

    /// <summary>Where the column with this key is shown, counted from the left.</summary>
    public int DisplayIndex(int key) => _order.FindIndex(c => c.Key == key);

    /// <summary>
    /// The display's pixels per DIP. Widths are laid out in whole pixels, rounded half away from zero as a
    /// Grid rounds its columns, so the cells line up with the headings exactly.
    /// </summary>
    public double Scale
    {
        get => _scale;
        set
        {
            if (!(value > 0) || value == _scale) return;
            _scale = value;
            Bump(false);
        }
    }

    double Px(double dips) => Math.Round(dips * _scale, MidpointRounding.AwayFromZero) / _scale;

    /// <summary>
    /// Where each column starts and how wide it is, by key, in a list <paramref name="listWidth"/> wide. A
    /// column that fills takes what the others leave at their usual widths (<see cref="TableColumn.UsualWidth"/>)
    /// and <see cref="Spare"/>, but never less than its minimum. So dragging another column's edge leaves it
    /// alone: the edge stays under the pointer and the columns right of it move, as in 1.5.1, which gave the
    /// file name the room its fixed columns left.
    /// </summary>
    public void Slots(double listWidth, Span<double> x, Span<double> width)
    {
        if (x.Length < Count || width.Length < Count) throw new ArgumentException("Room is needed for every column.");
        double taken = 0;
        int filling = 0;
        foreach (var c in _order)
        {
            if (c.Fills) filling++;
            else taken += Px(Math.Max(c.UsualWidth, c.MinWidth));
        }
        double left = filling > 0 ? (listWidth - taken - Spare) / filling : 0;
        double at = 0;
        foreach (var c in _order)
        {
            double w = c.Fills ? Math.Max(Px(c.MinWidth), Px(left)) : Px(Math.Max(c.Width, c.MinWidth));
            x[c.Key] = at;
            width[c.Key] = w;
            at += w;
        }
    }

    /// <summary>How wide the column with this key is laid out in a list <paramref name="listWidth"/> wide.</summary>
    public double WidthOf(int key, double listWidth)
    {
        Span<double> x = stackalloc double[Count], w = stackalloc double[Count];
        Slots(listWidth, x, w);
        return w[key];
    }

    /// <summary>
    /// A width someone chose, by dragging the column's edge or through a screen reader. It is never below the
    /// column's minimum, and never so wide that the edge, where it can be dragged back, leaves the list. A
    /// column that filled stops filling. A width chosen this way is kept until someone changes it again.
    /// </summary>
    public void Resize(int key, double width, double listWidth)
    {
        if (double.IsNaN(width)) throw new ArgumentOutOfRangeException(nameof(width));
        var c = ByKey(key);
        Span<double> x = stackalloc double[Count], w = stackalloc double[Count];
        Slots(listWidth, x, w);
        double most = listWidth > 0 ? Math.Max(c.MinWidth, listWidth - x[key]) : double.MaxValue;
        double next = Math.Max(c.MinWidth, Math.Min(most, Math.Round(width, MidpointRounding.AwayFromZero)));
        if (!c.Fills && c.SetByUser && next == c.Width) return;
        c.Width = next;
        c.Fills = false;
        c.SetByUser = true;
        Bump(false);
    }

    /// <summary>
    /// What a double click on a column's edge does, as in 1.5.1: the column gets <paramref name="width"/>, which
    /// fits its heading and the rows on screen. A column that filled the room at first (the file name) goes back
    /// to filling instead.
    /// </summary>
    public void AutoFit(int key, double width, double listWidth)
    {
        if (ByKey(key).FilledAtFirst) Fill(key);
        else Resize(key, Math.Ceiling(width), listWidth);
    }

    /// <summary>The column goes back to taking whatever room is left, as it did before anyone dragged it.</summary>
    public void Fill(int key)
    {
        var c = ByKey(key);
        if (c.Fills && !c.SetByUser) return;
        c.Fills = true;
        c.SetByUser = false;
        Bump(false);
    }

    /// <summary>Moves the column shown at <paramref name="from"/> so that it is shown at <paramref name="to"/>.</summary>
    public void Move(int from, int to)
    {
        if (from == to || from < 0 || to < 0 || from >= _order.Count || to >= _order.Count) return;
        var c = _order[from];
        _order.RemoveAt(from);
        _order.Insert(to, c);
        Bump(true);
    }

    /// <summary>
    /// Widths that suit Windows' text size: <paramref name="width"/> for a column nobody has resized, and
    /// <paramref name="minWidth"/> as the least any column may be. A width someone chose is kept as chosen;
    /// while it is below the minimum the column is laid out at the minimum, and back at the chosen width once
    /// the minimum falls again. Either way the new width becomes the column's usual one, which a column that
    /// fills leaves room for.
    /// </summary>
    public void Fit(int key, double width, double minWidth)
    {
        var c = ByKey(key);
        double usual = Math.Max(width, minWidth);
        double next = c.SetByUser ? c.Width : usual;
        if (c.MinWidth == minWidth && c.Width == next && c.UsualWidth == usual) return;
        c.MinWidth = minWidth;
        c.Width = next;
        c.UsualWidth = usual;
        Bump(false);
    }

    /// <summary>The order and widths as they are now, for <see cref="Restore"/> (Escape during a drag).</summary>
    public Saved Snapshot() =>
        new([.. _order.Select(c => c.Key)], [.. _order.OrderBy(c => c.Key).Select(c => (c.Width, c.Fills, c.SetByUser))]);

    /// <summary>Puts back the order and widths of a <see cref="Snapshot"/>.</summary>
    public void Restore(Saved saved)
    {
        bool reordered = !_order.Select(c => c.Key).SequenceEqual(saved.Order);
        var byKey = _order.ToDictionary(c => c.Key);
        _order.Clear();
        foreach (int key in saved.Order) _order.Add(byKey[key]);
        foreach (var c in _order)
        {
            (c.Width, c.Fills, c.SetByUser) = saved.States[c.Key];
            // A column nobody resized has its usual width, even if the text size changed since the snapshot.
            if (!c.SetByUser && !c.Fills) c.Width = c.UsualWidth;
        }
        Bump(reordered);
    }

    /// <summary>What <see cref="Snapshot"/> keeps.</summary>
    public sealed class Saved
    {
        internal Saved(int[] order, (double Width, bool Fills, bool SetByUser)[] states)
        {
            Order = order;
            States = states;
        }

        internal int[] Order { get; }
        internal (double Width, bool Fills, bool SetByUser)[] States { get; }
    }

    void Bump(bool reordered)
    {
        Version++;
        Changed?.Invoke(reordered);
    }
}
