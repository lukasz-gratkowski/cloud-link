using CloudLink.Core;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.System;

namespace CloudLink;

/// <summary>
/// The file list: a ListView whose rows are laid out in columns that can be dragged wider, narrower or to
/// another place by their headings, and which screen readers read as a table (FileTablePeers.cs), as 1.5.1's
/// WPF ListView with a GridView was. The columns and the rules for their widths are in <see cref="TableColumns"/>;
/// the template, the row template and the styles are in FileRows.xaml.
/// </summary>
public sealed partial class FileTable : ListView
{
    TableColumns _columns = new();
    XamlRoot? _root;

    internal ColumnHeaderRow? HeaderRow { get; private set; }

    public TableColumns Columns
    {
        get => _columns;
        set
        {
            _columns.Changed -= OnColumnsChanged;
            _columns = value;
            if (XamlRoot is { } root) _columns.Scale = root.RasterizationScale;
            _columns.Changed += OnColumnsChanged;
            HeaderRow?.Build();
            OnColumnsChanged(true);
        }
    }

    /// <summary>The headings' text got taller or shorter: the first layout, or Windows' text size changed.</summary>
    public event EventHandler? HeadingsResized;

    internal void OnHeadingsResized() => HeadingsResized?.Invoke(this, EventArgs.Empty);

    public FileTable()
    {
        // Widths are whole pixels of the screen the window is on.
        Loaded += (_, _) =>
        {
            if (XamlRoot is not { } root || root == _root) return;
            if (_root is not null) _root.Changed -= OnRootChanged;
            _root = root;
            _root.Changed += OnRootChanged;
            _columns.Scale = root.RasterizationScale;
        };
        Unloaded += (_, _) =>
        {
            if (_root is not null) _root.Changed -= OnRootChanged;
            _root = null;
        };
        // A row made, or made again for another file, after the columns changed is laid out anew.
        ContainerContentChanging += (_, e) =>
        {
            if (e.ItemContainer.ContentTemplateRoot is RowCells cells && cells.LaidOutFor != _columns.Version) cells.InvalidateMeasure();
        };
    }

    void OnRootChanged(XamlRoot sender, XamlRootChangedEventArgs e) => _columns.Scale = sender.RasterizationScale;

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        HeaderRow = GetTemplateChild("ColumnHeaders") as ColumnHeaderRow;
        if (HeaderRow is not null)
        {
            HeaderRow.Table = this;
            HeaderRow.Build();
        }
    }

    protected override DependencyObject GetContainerForItemOverride() => new TableRow();
    protected override bool IsItemItsOwnContainerOverride(object item) => item is TableRow;
    protected override AutomationPeer OnCreateAutomationPeer() => new FileTablePeer(this);

    void OnColumnsChanged(bool reordered)
    {
        HeaderRow?.InvalidateMeasure();
        foreach (var cells in RealisedRows()) cells.InvalidateMeasure();
        if (reordered && FrameworkElementAutomationPeer.FromElement(this) is { } peer)
            peer.RaiseStructureChangedEvent(AutomationStructureChangeType.ChildrenReordered, peer);
    }

    internal IEnumerable<RowCells> RealisedRows()
    {
        if (ItemsPanelRoot is not Panel panel) yield break;
        foreach (var child in panel.Children)
            if (child is SelectorItem { ContentTemplateRoot: RowCells cells }) yield return cells;
    }

    /// <summary>
    /// What a double click on a column's edge does, as in 1.5.1: the column fits its heading and the rows on
    /// screen. The file name goes back to taking the room that is left instead (<see cref="TableColumns.AutoFit"/>).
    /// </summary>
    internal void AutoFit(int key)
    {
        var column = _columns.ByKey(key);
        double width = column.MinWidth;
        if (!column.FilledAtFirst)
        {
            width = Math.Max(width, HeaderRow?.HeadingWidth(key) ?? 0);
            foreach (var cells in RealisedRows())
            {
                if (cells.Cell(key) is not { } cell) continue;
                cell.Measure(new Size(double.PositiveInfinity, cells.ActualHeight > 0 ? cells.ActualHeight : 42));
                width = Math.Max(width, cell.DesiredSize.Width + 4);
                cells.InvalidateMeasure();
            }
        }
        _columns.AutoFit(key, width, HeaderRow?.ActualWidth ?? 0);
    }

    /// <summary>The cells of the row showing file <paramref name="index"/>, scrolling to the row first when <paramref name="realise"/> and it is not on screen.</summary>
    internal RowCells? RowAt(int index, bool realise)
    {
        if (index < 0 || index >= Items.Count) return null;
        if (ContainerFromIndex(index) is SelectorItem { ContentTemplateRoot: RowCells cells }) return cells;
        if (!realise) return null;
        ScrollIntoView(Items[index]);
        UpdateLayout();
        return ContainerFromIndex(index) is SelectorItem { ContentTemplateRoot: RowCells again } ? again : null;
    }
}

/// <summary>A row of the list. Screen readers see a DataItem whose children are its cells, in the order the columns are shown.</summary>
public sealed partial class TableRow : ListViewItem
{
    protected override AutomationPeer OnCreateAutomationPeer() => new TableRowPeer(this);
}

/// <summary>Lays out a row's cells in the table's column order and widths.</summary>
public sealed partial class RowCells : Panel
{
    FileTable? _table;

    /// <summary>The <see cref="TableColumns.Version"/> the cells were last laid out for.</summary>
    internal int LaidOutFor { get; private set; } = -1;

    internal FileTable? Table => _table ??= FindTable(this);

    internal static FileTable? FindTable(DependencyObject from)
    {
        var at = VisualTreeHelper.GetParent(from);
        while (at is not null and not FileTable) at = VisualTreeHelper.GetParent(at);
        return at as FileTable;
    }

    internal TableCell? Cell(int key)
    {
        foreach (var child in Children)
            if (child is TableCell c && c.Column == key) return c;
        return null;
    }

    internal SelectorItem? Container
    {
        get
        {
            var at = VisualTreeHelper.GetParent(this);
            while (at is not null and not SelectorItem) at = VisualTreeHelper.GetParent(at);
            return at as SelectorItem;
        }
    }

    /// <summary>Which slot a child goes in; anything that is not a cell of a known column gets the whole row.</summary>
    static int KeyOf(UIElement child, int columns) => child is TableCell c && c.Column >= 0 && c.Column < columns ? c.Column : -1;

    protected override Size MeasureOverride(Size available)
    {
        double width = double.IsInfinity(available.Width) ? 900 : available.Width;
        var columns = Table?.Columns;
        int n = columns?.Count ?? 0;
        Span<double> x = stackalloc double[n], w = stackalloc double[n];
        if (columns is not null)
        {
            columns.Slots(width, x, w);
            LaidOutFor = columns.Version;
        }
        double height = 0;
        foreach (var child in Children)
        {
            int key = KeyOf(child, n);
            child.Measure(new Size(key >= 0 ? w[key] : width, available.Height));
            height = Math.Max(height, child.DesiredSize.Height);
        }
        return new Size(width, double.IsInfinity(available.Height) ? height : available.Height);
    }

    protected override Size ArrangeOverride(Size final)
    {
        var columns = Table?.Columns;
        int n = columns?.Count ?? 0;
        Span<double> x = stackalloc double[n], w = stackalloc double[n];
        columns?.Slots(final.Width, x, w);
        foreach (var child in Children)
        {
            int key = KeyOf(child, n);
            child.Arrange(key >= 0 ? new Rect(x[key], 0, w[key], final.Height) : new Rect(0, 0, final.Width, final.Height));
        }
        return final;
    }
}

/// <summary>One cell of a row. Screen readers read it as a table cell, with its column's heading.</summary>
public partial class TableCell : Grid
{
    /// <summary>Which column (<see cref="TableColumn.Key"/>): File 0, Size 1, Progress 2, Status 3.</summary>
    public int Column { get; set; }

    protected override AutomationPeer OnCreateAutomationPeer() => new TableCellPeer(this);

    /// <summary>What a screen reader reads for the cell: its texts, or a bar's value as a percentage.</summary>
    internal string Readable()
    {
        var parts = new List<string>();
        Collect(this, parts);
        return string.Join(" ", parts);
    }

    /// <summary>The cell shows a bar (the progress cell), which screen readers can read on its own.</summary>
    internal bool HoldsBar() => Find<RangeBase>(this);

    static bool Find<T>(DependencyObject at)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(at); i++)
        {
            var child = VisualTreeHelper.GetChild(at, i);
            if (child is T || Find<T>(child)) return true;
        }
        return false;
    }

    static void Collect(DependencyObject at, List<string> parts)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(at); i++)
        {
            var child = VisualTreeHelper.GetChild(at, i);
            switch (child)
            {
                case TextBlock t:
                    if (!string.IsNullOrEmpty(t.Text)) parts.Add(t.Text);
                    break;
                case RangeBase r:
                    parts.Add($"{r.Value:0}%");
                    break;
                default:
                    Collect(child, parts);
                    break;
            }
        }
    }

    internal RowCells? Cells => Parent as RowCells;
}

/// <summary>The header: a heading per column, an edge to drag between them, and what shows while a heading is moved.</summary>
public sealed partial class ColumnHeaderRow : Panel
{
    readonly List<ColumnHeader> _headers = [];
    readonly List<ColumnGripper> _grippers = [];
    readonly List<Rectangle> _lines = [];
    readonly Border _ghost;
    readonly TextBlock _ghostText;
    readonly Rectangle _indicator;

    internal FileTable? Table { get; set; }

    // A press on a heading (it may become a move) or on an edge (a resize).
    UIElement? _pressedBy;
    ColumnHeader? _pressed;
    int _resizing = -1;
    bool _resized, _moving;
    double _startX, _startWidth, _grab, _ghostX;
    int _target = -1;
    TableColumns.Saved? _before;
    UIElement? _keys;

    // One delegate for AddHandler and RemoveHandler: C#/WinRT wraps each delegate object in a COM object of its
    // own, and WinUI removes a handler only when it gets the same one it was given. A new delegate made from
    // the same method would be left in place, and would go on taking every Escape after the drag.
    readonly KeyEventHandler _onKey;

    /// <summary>How far the pointer moves on a pressed heading before it becomes a move (WPF's 4).</summary>
    const double Threshold = 4;

    public ColumnHeaderRow()
    {
        _onKey = OnKey;
        _ghostText = new TextBlock { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        _ghost = new Border
        {
            Child = _ghostText, Opacity = 0.85, CornerRadius = new CornerRadius(4), Visibility = Visibility.Collapsed, IsHitTestVisible = false,
            Style = (Style)Application.Current.Resources["ColumnGhostStyle"],
        };
        _ghost.SetValue(AutomationProperties.AccessibilityViewProperty, AccessibilityView.Raw);
        _indicator = new Rectangle
        {
            Width = 2, Visibility = Visibility.Collapsed, IsHitTestVisible = false,
            Style = (Style)Application.Current.Resources["ColumnDropStyle"],
        };
        _indicator.SetValue(AutomationProperties.AccessibilityViewProperty, AccessibilityView.Raw);
        Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        SizeChanged += (_, e) => Clip = new RectangleGeometry { Rect = new Rect(0, 0, e.NewSize.Width, e.NewSize.Height) };
    }

    internal void Build()
    {
        Children.Clear();
        _headers.Clear();
        _grippers.Clear();
        _lines.Clear();
        if (Table is null) return;
        var byKey = Table.Columns.InOrder.OrderBy(c => c.Key).ToList();
        foreach (var column in byKey)
        {
            // One heading is enough to notice a new text size: they all have the same font.
            var header = new ColumnHeader(this, column, watchesTextSize: column == byKey[0]);
            _headers.Add(header);
            Children.Add(header);
        }
        // The line at each column's right edge, as 1.5.1's GridView drew them.
        foreach (var column in byKey)
        {
            var line = new Rectangle
            {
                Width = 2, Height = 16, IsHitTestVisible = false, Tag = column.Key,
                Style = (Style)Application.Current.Resources["ColumnLineStyle"],
            };
            line.SetValue(AutomationProperties.AccessibilityViewProperty, AccessibilityView.Raw);
            _lines.Add(line);
            Children.Add(line);
        }
        foreach (var column in byKey)
        {
            var gripper = new ColumnGripper(this, column.Key);
            _grippers.Add(gripper);
            Children.Add(gripper);
        }
        Children.Add(_ghost);
        Children.Add(_indicator);
        InvalidateMeasure();
    }

    internal IEnumerable<ColumnHeader> HeadersInOrder =>
        Table is null ? [] : Table.Columns.InOrder.Select(c => _headers.First(h => h.Key == c.Key));

    internal ColumnHeader? Header(int key) => _headers.FirstOrDefault(h => h.Key == key);

    internal TextBlock? HeadingText(int key) => Header(key)?.Text;

    /// <summary>How wide a column must be for its heading to show whole, and a little room before the next line.</summary>
    internal double HeadingWidth(int key)
    {
        if (HeadingText(key) is not { } t) return 0;
        var probe = new TextBlock { Text = t.Text, FontFamily = t.FontFamily, FontSize = t.FontSize, FontWeight = t.FontWeight, Margin = t.Margin };
        probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return probe.DesiredSize.Width + 4;
    }

    protected override Size MeasureOverride(Size available)
    {
        double width = double.IsInfinity(available.Width) ? 900 : available.Width;
        int n = Table?.Columns.Count ?? 0;
        Span<double> x = stackalloc double[n], w = stackalloc double[n];
        Table?.Columns.Slots(width, x, w);
        foreach (var h in _headers) h.Measure(new Size(w[h.Key], available.Height));
        foreach (var g in _grippers) g.Measure(new Size(ColumnGripper.Reach, available.Height));
        foreach (var l in _lines) l.Measure(new Size(2, 16));
        _ghost.Measure(available);
        _indicator.Measure(available);
        return new Size(width, double.IsInfinity(available.Height) ? 32 : available.Height);
    }

    protected override Size ArrangeOverride(Size final)
    {
        int n = Table?.Columns.Count ?? 0;
        Span<double> x = stackalloc double[n], w = stackalloc double[n];
        Table?.Columns.Slots(final.Width, x, w);
        foreach (var h in _headers) h.Arrange(new Rect(x[h.Key], 0, w[h.Key], final.Height));
        // A column's line starts at its right edge (where the old header Grid drew it); the grip reaches a little to the left.
        foreach (var g in _grippers) g.Arrange(new Rect(x[g.Key] + w[g.Key] - ColumnGripper.Left, 0, ColumnGripper.Reach, final.Height));
        foreach (var l in _lines)
        {
            int k = (int)l.Tag;
            l.Arrange(new Rect(x[k] + w[k], (final.Height - 16) / 2, 2, 16));
        }
        if (_moving && _pressed is not null)
        {
            _ghost.Arrange(new Rect(_ghostX, 0, w[_pressed.Key], final.Height));
            _indicator.Arrange(new Rect(Math.Max(0, BoundaryX(_target, x, w) - 1), 0, 2, final.Height));
        }
        else
        {
            _ghost.Arrange(default);
            _indicator.Arrange(default);
        }
        return final;
    }

    /// <summary>The left edge of the column shown at <paramref name="index"/>, or the right edge of the last.</summary>
    double BoundaryX(int index, Span<double> x, Span<double> w)
    {
        var order = Table!.Columns.InOrder;
        if (index < order.Count) return x[order[index].Key];
        var last = order[^1];
        return x[last.Key] + w[last.Key];
    }

    // ---- pressing, moving, releasing (the pointer handlers call these with the pointer's x in this row) ----

    internal void PressHeading(ColumnHeader header, double x, UIElement by)
    {
        Cancel();
        _pressed = header;
        _pressedBy = by;
        _startX = x;
        _moving = false;
    }

    internal void PressEdge(int key, double x, UIElement by)
    {
        if (Table is null) return;
        Cancel();
        _resizing = key;
        _resized = false;
        _pressedBy = by;
        _startX = x;
        _startWidth = Table.Columns.WidthOf(key, ActualWidth);
        _before = Table.Columns.Snapshot();
        WatchEscape(true);
    }

    internal void MoveTo(double x)
    {
        if (Table is null) return;
        if (_resizing >= 0)
        {
            // A press without a move changes nothing: a click on the file name's edge leaves it filling.
            if (!_resized && x == _startX) return;
            _resized = true;
            Table.Columns.Resize(_resizing, _startWidth + (x - _startX), ActualWidth);
            return;
        }
        if (_pressed is null) return;
        if (!_moving)
        {
            if (Math.Abs(x - _startX) <= Threshold) return;
            _moving = true;
            Span<double> sx = stackalloc double[Table.Columns.Count], sw = stackalloc double[Table.Columns.Count];
            Table.Columns.Slots(ActualWidth, sx, sw);
            _grab = _startX - sx[_pressed.Key];
            _ghostText.Text = _pressed.Text.Text;
            _ghostText.FontSize = _pressed.Text.FontSize;
            _ghost.Visibility = _indicator.Visibility = Visibility.Visible;
            WatchEscape(true);
        }
        _ghostX = x - _grab;
        _target = TargetIndex(x);
        InvalidateArrange();
    }

    internal void Release(double x)
    {
        if (Table is null) return;
        if (_resizing >= 0)
        {
            MoveTo(x);
            End();
            return;
        }
        if (_pressed is null) return;
        if (_moving)
        {
            MoveTo(x);
            int from = Table.Columns.DisplayIndex(_pressed.Key);
            int to = _target > from ? _target - 1 : _target;
            End();
            Table.Columns.Move(from, to);
            return;
        }
        End();
    }

    /// <summary>Escape, or the pointer taken away (Alt+Tab): a move is dropped, a resize goes back to the width it had.</summary>
    internal void Cancel()
    {
        if (_resizing >= 0 && _resized && _before is not null && Table is not null) Table.Columns.Restore(_before);
        End();
    }

    void End()
    {
        var by = _pressedBy;
        _pressed = null;
        _pressedBy = null;
        _resizing = -1;
        _resized = _moving = false;
        _target = -1;
        _before = null;
        _ghost.Visibility = _indicator.Visibility = Visibility.Collapsed;
        WatchEscape(false);
        by?.ReleasePointerCaptures();
        InvalidateArrange();
    }

    internal bool IsPressedBy(UIElement element) => _pressedBy == element;

    /// <summary>Where a heading dropped at <paramref name="x"/> goes: before the first column whose middle is right of it.</summary>
    int TargetIndex(double x)
    {
        Span<double> sx = stackalloc double[Table!.Columns.Count], sw = stackalloc double[Table.Columns.Count];
        Table.Columns.Slots(ActualWidth, sx, sw);
        var order = Table.Columns.InOrder;
        for (int i = 0; i < order.Count; i++)
            if (x < sx[order[i].Key] + sw[order[i].Key] / 2) return i;
        return order.Count;
    }

    void WatchEscape(bool on)
    {
        if (on && _keys is null && XamlRoot?.Content is UIElement root)
        {
            _keys = root;
            _keys.AddHandler(PreviewKeyDownEvent, _onKey, true);
        }
        else if (!on && _keys is not null)
        {
            _keys.RemoveHandler(PreviewKeyDownEvent, _onKey);
            _keys = null;
        }
    }

    void OnKey(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Escape) return;
        Cancel();
        e.Handled = true;
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new HeaderRowPeer(this);
}

/// <summary>A column heading. Dragging it moves the column.</summary>
public sealed partial class ColumnHeader : Grid
{
    readonly ColumnHeaderRow _row;

    public int Key { get; }

    internal TextBlock Text { get; }

    internal ColumnHeaderRow Row => _row;

    internal ColumnHeader(ColumnHeaderRow row, TableColumn column, bool watchesTextSize)
    {
        _row = row;
        Key = column.Key;
        // The same AutomationId in every language, for tools that look for a heading.
        if (column.Id.Length > 0) Name = column.Id;
        Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        Text = new TextBlock { Text = column.Header, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        Text.SetValue(AutomationProperties.AccessibilityViewProperty, AccessibilityView.Raw);
        if (watchesTextSize)
            Text.SizeChanged += (_, e) => { if (e.NewSize.Height != e.PreviousSize.Height) _row.Table?.OnHeadingsResized(); };
        Children.Add(Text);
        PointerPressed += (_, e) =>
        {
            var point = e.GetCurrentPoint(_row);
            if (!point.Properties.IsLeftButtonPressed || !CapturePointer(e.Pointer)) return;
            _row.PressHeading(this, point.Position.X, this);
            e.Handled = true;
        };
        PointerMoved += (_, e) =>
        {
            if (!_row.IsPressedBy(this)) return;
            _row.MoveTo(e.GetCurrentPoint(_row).Position.X);
            e.Handled = true;
        };
        PointerReleased += (_, e) =>
        {
            if (!_row.IsPressedBy(this)) return;
            _row.Release(e.GetCurrentPoint(_row).Position.X);
            e.Handled = true;
        };
        PointerCaptureLost += (_, _) => { if (_row.IsPressedBy(this)) _row.Cancel(); };
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new ColumnHeaderPeer(this);
}

/// <summary>The edge right of a column: drag it to resize the column, double-click it to fit the column.</summary>
public sealed partial class ColumnGripper : Grid
{
    readonly ColumnHeaderRow _row;

    public int Key { get; }

    /// <summary>The grip reaches this far left of the column's edge, and is <see cref="Reach"/> wide in all.</summary>
    public const double Left = 3, Reach = 8;

    internal ColumnGripper(ColumnHeaderRow row, int key)
    {
        _row = row;
        Key = key;
        Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        SetValue(AutomationProperties.AccessibilityViewProperty, AccessibilityView.Raw);
        ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.SizeWestEast);
        PointerPressed += (_, e) =>
        {
            var point = e.GetCurrentPoint(_row);
            if (!point.Properties.IsLeftButtonPressed || !CapturePointer(e.Pointer)) return;
            _row.PressEdge(Key, point.Position.X, this);
            e.Handled = true;
        };
        PointerMoved += (_, e) =>
        {
            if (!_row.IsPressedBy(this)) return;
            _row.MoveTo(e.GetCurrentPoint(_row).Position.X);
            e.Handled = true;
        };
        PointerReleased += (_, e) =>
        {
            if (!_row.IsPressedBy(this)) return;
            _row.Release(e.GetCurrentPoint(_row).Position.X);
            e.Handled = true;
        };
        PointerCaptureLost += (_, _) => { if (_row.IsPressedBy(this)) _row.Cancel(); };
        DoubleTapped += (_, e) =>
        {
            _row.Table?.AutoFit(Key);
            e.Handled = true;
        };
    }
}
