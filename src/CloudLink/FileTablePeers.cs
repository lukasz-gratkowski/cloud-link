using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace CloudLink;

// What screen readers see of the file list (FileTable.cs), as in 1.5.1's WPF ListView with a GridView: a
// DataGrid with the Grid and Table patterns whose first child is a Header of HeaderItems (which a screen reader
// can resize), then a DataItem for each row, named by the row, whose children are its cells with GridItem and
// TableItem (row, column and heading). Narrator can then move cell by cell and read each cell's heading.
//
// WinUI 2.7.2 does not pass the table's own list of headings (Table.ColumnHeaders) on to screen readers: its
// wrapper for every XAML ITableProvider drops them (fixed upstream in microsoft-ui-xaml after 2.7.2).
// GetColumnHeaders below returns them anyway, for when WinUI ships the fix; the heading of each cell
// (TableItem) does come through.

/// <summary>The list as a table (DataGrid with Grid and Table), with the header row as its first child.</summary>
public sealed partial class FileTablePeer(FileTable owner) : ListViewAutomationPeer(owner), IGridProvider, ITableProvider
{
    FileTable Table => (FileTable)Owner;

    protected override object GetPatternCore(PatternInterface pattern) =>
        pattern is PatternInterface.Grid or PatternInterface.Table ? this : base.GetPatternCore(pattern);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.DataGrid;

    protected override IList<AutomationPeer> GetChildrenCore()
    {
        var rows = base.GetChildrenCore() ?? [];
        var children = new List<AutomationPeer>(rows.Count + 1);
        if (Table.HeaderRow is { } header && FrameworkElementAutomationPeer.CreatePeerForElement(header) is { } peer) children.Add(peer);
        children.AddRange(rows);
        return children;
    }

    public int RowCount => Table.Items.Count;

    public int ColumnCount => Table.Columns.Count;

    /// <summary>The cell at a row and a column as shown. A row that is not on screen is scrolled to first, as in WPF.</summary>
    public IRawElementProviderSimple GetItem(int row, int column)
    {
        if (row < 0 || row >= RowCount) throw new ArgumentOutOfRangeException(nameof(row));
        if (column < 0 || column >= ColumnCount) throw new ArgumentOutOfRangeException(nameof(column));
        int key = Table.Columns.InOrder[column].Key;
        var cell = Table.RowAt(row, realise: true)?.Cell(key);
        return cell is null ? null! : ProviderFromPeer(FrameworkElementAutomationPeer.CreatePeerForElement(cell));
    }

    public RowOrColumnMajor RowOrColumnMajor => RowOrColumnMajor.RowMajor;

    public IRawElementProviderSimple[] GetColumnHeaders() =>
        Table.HeaderRow is { } header
            ? [.. header.HeadersInOrder.Select(h => ProviderFromPeer(FrameworkElementAutomationPeer.CreatePeerForElement(h)))]
            : [];

    public IRawElementProviderSimple[] GetRowHeaders() => [];
}

/// <summary>A row: a DataItem (as in 1.5.1), named by its file, whose children are its cells in the order the columns are shown.</summary>
public sealed partial class TableRowPeer(TableRow owner) : ListViewItemAutomationPeer(owner)
{
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.DataItem;

    protected override IList<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();
        if (children is null || children.Count < 2 || RowCells.FindTable((TableRow)Owner) is not { } table) return children!;
        return [.. children.OrderBy(p => p is TableCellPeer c ? table.Columns.DisplayIndex(c.Key) : -1)];
    }
}

/// <summary>A cell, with its row, its column as shown and its column's heading.</summary>
public sealed partial class TableCellPeer(TableCell owner) : FrameworkElementAutomationPeer(owner), IGridItemProvider, ITableItemProvider
{
    TableCell Cell => (TableCell)Owner;

    internal int Key => Cell.Column;

    FileTable? Table => Cell.Cells?.Table;

    protected override object GetPatternCore(PatternInterface pattern) =>
        pattern is PatternInterface.GridItem or PatternInterface.TableItem ? this : base.GetPatternCore(pattern);

    // The progress cell keeps its bar inside (RangeValue); the others are read as text, as 1.5.1's Size cell was.
    protected override AutomationControlType GetAutomationControlTypeCore() => Cell.HoldsBar() ? AutomationControlType.Custom : AutomationControlType.Text;

    protected override string GetClassNameCore() => nameof(TableCell);

    protected override string GetNameCore() => base.GetNameCore() is { Length: > 0 } name ? name : Cell.Readable();

    protected override bool IsControlElementCore() => true;

    protected override bool IsContentElementCore() => true;

    public int Row => Table is { } t && Cell.Cells?.Container is { } row ? t.IndexFromContainer(row) : -1;

    public int Column => Table?.Columns.DisplayIndex(Key) ?? Key;

    public int RowSpan => 1;

    public int ColumnSpan => 1;

    public IRawElementProviderSimple ContainingGrid =>
        Table is { } t ? ProviderFromPeer(FrameworkElementAutomationPeer.CreatePeerForElement(t)) : null!;

    public IRawElementProviderSimple[] GetColumnHeaderItems() =>
        Table?.HeaderRow?.Header(Key) is { } h ? [ProviderFromPeer(FrameworkElementAutomationPeer.CreatePeerForElement(h))] : [];

    public IRawElementProviderSimple[] GetRowHeaderItems() => [];
}

/// <summary>The header row: a Header whose children are the headings in the order they are shown.</summary>
public sealed partial class HeaderRowPeer(ColumnHeaderRow owner) : FrameworkElementAutomationPeer(owner)
{
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Header;

    protected override string GetClassNameCore() => nameof(ColumnHeaderRow);

    protected override bool IsContentElementCore() => false;

    protected override IList<AutomationPeer> GetChildrenCore() =>
        [.. ((ColumnHeaderRow)Owner).HeadersInOrder.Select(h => (AutomationPeer)FrameworkElementAutomationPeer.CreatePeerForElement(h))];
}

/// <summary>A heading: a HeaderItem that a screen reader (or any UIA client) can resize, as in 1.5.1.</summary>
public sealed partial class ColumnHeaderPeer(ColumnHeader owner) : FrameworkElementAutomationPeer(owner), ITransformProvider
{
    ColumnHeader Header => (ColumnHeader)Owner;

    protected override object GetPatternCore(PatternInterface pattern) =>
        pattern == PatternInterface.Transform ? this : base.GetPatternCore(pattern);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.HeaderItem;

    protected override string GetClassNameCore() => nameof(ColumnHeader);

    protected override string GetNameCore() => base.GetNameCore() is { Length: > 0 } name ? name : Header.Text.Text;

    protected override bool IsContentElementCore() => false;

    protected override IList<AutomationPeer> GetChildrenCore() => [];

    public bool CanMove => false;

    public bool CanResize => true;

    public bool CanRotate => false;

    public void Move(double x, double y) => throw new InvalidOperationException();

    public void Rotate(double degrees) => throw new InvalidOperationException();

    /// <summary>The width in DIPs, as WPF took it, within the column's limits; the height is the header's and stays.</summary>
    public void Resize(double width, double height)
    {
        if (width < 0 || double.IsNaN(width)) throw new ArgumentOutOfRangeException(nameof(width));
        Header.Row.Table?.Columns.Resize(Header.Key, width, Header.Row.ActualWidth);
    }
}
