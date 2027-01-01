// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;

namespace Cmu200.App.Views;

/// <summary>What is in front of a row that belongs to something in the plot: a check mark to show it there, and its color.</summary>
public sealed record RowMark(bool On, string Color, string Name, bool Fixed = false);

/// <summary>
/// A table with results that change all the time: the texts are replaced in place, so the selected row and the position of the scroll bar stay. A click on the title of a column sorts the rows by it. All row numbers in the methods and events
/// are those of the rows as they were given to <see cref="Set"/>, whatever the order on the screen is.
/// </summary>
public sealed class ResultTable : ContentControl
{
    private readonly Grid _g = new(); private readonly TextBlock _empty = UiKit.Colored("", "TextSecondary", 13); private TextBlock[,] _t = new TextBlock[0, 0]; private Border[] _row = []; private string[] _head = []; private readonly double[] _min; private readonly ScrollViewer _sv; private string[][] _last = []; private string?[]? _brush; private CheckBox[] _on = []; private Button[] _chip = []; private RowMark[] _marks = []; private bool _own; private int[] _order = []; private int _by = -1; private bool _down; private string _byName = "";
    /// <summary>1 when there is a column with check marks and colors before the texts.</summary>
    private int _off; /// <summary>The check mark of a row was changed.</summary>
    public event Action<int, bool>? Checked; /// <summary>A click on the color of a row.</summary>
    public event Action<int, FrameworkElement>? ColorAsked; /// <summary>The right mouse button on a row.</summary>
    public event Action<int>? MenuAsked;
    public int Selected { get; private set; } = -1; /// <summary>Another row is selected; −1 = none, after a click on the selected row.</summary>
    public event Action<int>? Picked; public event Action<int>? Opened; public string EmptyText { get => _empty.Text; set => _empty.Text = value; }
    /// <summary>What the check mark in front of a row does.</summary>
    public string MarkTip { get; init; } = "Show in the plot. Without the mark it is hidden there, but still measured.";
    /// <summary>Rows that stay together at any order: those with a lower number are above the others. For a reference that is always the first one, or a total that is the last one.</summary>
    public Func<int, int>? Group { get; set; }
    /// <summary>The column that sorts the rows (−1 = the normal order), and its direction.</summary>
    public (int Column, bool Down) Sorting => (_by, _down); /// <summary>The rows as they are on the screen, from above.</summary>
    public IReadOnlyList<int> Order => _order;
    /// <summary>A click on the title of a column: upwards, downwards, and then the normal order again.</summary>
    public void SortBy(int c) { if (c < 0 || c >= _head.Length) return; if (_by != c) (_by, _down) = (c, false); else if (!_down) _down = true; else _by = -1; _byName = _by < 0 ? "" : _head[c]; Titles(); Fill(); }
    /// <summary>The titles of the columns, and what the right mouse button offers on a row: for the help.</summary>
    public IReadOnlyList<string> Columns => _head; public Func<IEnumerable<string>>? MenuTexts { get; set; }
    private void Titles() { for (int c = 0; c < _head.Length; c++) { string s = c == _by ? _head[c] + (_down ? " ▼" : " ▲") : _head[c]; if (_g.Children[c] is TextBlock t && t.Text != s) t.Text = s; } }
    // ------------------------------------------------------------ cells that can be changed
    private readonly Dictionary<int, ValueBox> _boxes = []; private readonly Border _frame = new() { IsHitTestVisible = false, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), HorizontalAlignment = HorizontalAlignment.Left, Visibility = Visibility.Collapsed };
    /// <summary>The row and the column that are being changed; −1 = none.</summary>
    public int EditRow { get; private set; } = -1; public int EditColumn { get; private set; } = -1; public ValueBox? EditBox => EditColumn < 0 ? null : _boxes[EditColumn];
    /// <summary>The values of this column can be changed in the table itself: a click on a cell puts this box there. It asks <see cref="EditRow"/> which row it is for.</summary>
    public void Editable(int column, ValueBox box)
    {
        _boxes[column] = box; if (!_ready.Add(box)) return; (box.MinHeight, box.MinWidth, box.Padding, box.FontSize, box.HorizontalAlignment, box.HorizontalContentAlignment, box.VerticalContentAlignment, box.Visibility) = (0, 0, new Thickness(5, 0, 4, 0), 13.5, HorizontalAlignment.Left, HorizontalAlignment.Left, VerticalAlignment.Center, Visibility.Collapsed);
        // the menu of the right mouse button and another program also take the keyboard, but then the box is still the one with the focus in this window
        box.LostKeyboardFocus += (_, _) => { if (ReferenceEquals(EditBox, box) && !box.IsFocused) Leave(); };
    }
    private readonly HashSet<ValueBox> _ready = [];
    /// <summary>All columns that can be changed from now on, for a table that does not always show the same: call it before <see cref="Set"/>.</summary>
    public void Cells(IReadOnlyList<(int Column, ValueBox Box)> l) { if (l.Count == _boxes.Count && l.All(q => _boxes.TryGetValue(q.Column, out var b) && ReferenceEquals(b, q.Box))) return; Leave(); _boxes.Clear(); foreach (var (c, b) in l) Editable(c, b); _head = []; /* the next Set makes the table again */ }
    /// <summary>Opens a cell to change it.</summary>
    public void Edit(int row, int column)
    {
        if (!_boxes.TryGetValue(column, out var b) || row < 0 || row >= _last.Length) return; Leave(); if (Selected != row) { Select(row); Picked?.Invoke(row); } _frame.Visibility = Visibility.Collapsed;
        (EditRow, EditColumn, b.Width, b.FontFamily) = (row, column, CellWidth(column), _empty.FontFamily); Grid.SetColumn(b, column + _off); Place(); b.Refresh(true); b.Visibility = Visibility.Visible; b.UpdateLayout(); b.BringIntoView(); b.Focus(); b.SelectAll();
    }
    /// <summary>Closes the open cell without a change; a value that was entered before stays.</summary>
    public void Leave() { if (EditBox is not { } b) return; bool had = b.IsKeyboardFocusWithin; b.Refresh(true); EditColumn = -1; if (had) TakeFocus(); b.Visibility = Visibility.Collapsed; EditRow = -1; }
    private void Place() { if (EditBox is { } b) Grid.SetRow(b, Array.IndexOf(_order, EditRow) + 1); }
    private double CellWidth(int c) => Math.Min(_g.ColumnDefinitions[c + _off].ActualWidth, 160);
    /// <summary>The column at a place, only when it can be changed.</summary>
    private int CellAt(double x) { foreach (int c in _boxes.Keys) { double a = _g.ColumnDefinitions[c + _off].Offset; if (x >= a && x < a + CellWidth(c)) return c; } return -1; }
    private void Hover(int place, int c, Border row) { bool on = c >= 0 && !(EditRow == Row(place) && EditColumn == c); row.Cursor = c >= 0 ? Cursors.IBeam : null; row.ToolTip = on ? $"{_boxes[c].RangeText}\nClick to change this value." : null; _frame.Visibility = on ? Visibility.Visible : Visibility.Collapsed; if (!on) return; _frame.SetResourceReference(Border.BorderBrushProperty, Row(place) == Selected ? "TextPrimary" : "TextSecondary"); _frame.Width = CellWidth(c); Grid.SetRow(_frame, place + 1); Grid.SetColumn(_frame, c + _off); }
    /// <summary>A key in an open cell. Enter and the arrows go to the row below or above, Tab to the next cell, Esc closes without a change. A value that is refused keeps the cell open.</summary>
    public async Task Press(Key k, bool back = false)
    {
        if (EditBox is not { } b) return; if (k == Key.Escape) { Leave(); return; } int[] cols = [.. _boxes.Keys.Order()]; int i = Array.IndexOf(cols, EditColumn), to = Array.IndexOf(_order, EditRow) + (k switch { Key.Enter or Key.Down => 1, Key.Up => -1, _ => 0 }); if (k == Key.Tab) { i += back ? -1 : 1; if (i < 0) (i, to) = (cols.Length - 1, to - 1); else if (i >= cols.Length) (i, to) = (0, to + 1); }
        int next = to >= 0 && to < _order.Length ? _order[to] : -1; if (!await b.ApplyAsync()) return; if (next >= 0) Edit(next, cols[i]); else if (k is Key.Enter or Key.Tab) Leave();
    }
    public double WidestLast { get; set; } = 170; /// <summary>The table is in a card with this padding at the right: there the scroll bar comes.</summary>
    public ResultTable(double inCard = 12, params double[] minWidths) { _min = minWidths; Focusable = false; var s = new StackPanel(); s.Children.Add(_g); _empty.Margin = new Thickness(4, 6, 0, 0); s.Children.Add(_empty); _sv = UiKit.Side(s, false, false, inCard); _sv.Focusable = true; _sv.FocusVisualStyle = null; _sv.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto; _sv.KeyDown += (_, e) => { if (e.Handled || EditColumn >= 0 || Keyboard.Modifiers != ModifierKeys.Control || _last.Length == 0) return; if (e.Key == Key.C) { e.Handled = true; Copy(); } else if (e.Key == Key.A) { e.Handled = true; SelectAll(); } }; _sv.SizeChanged += (_, _) => Fit(); _g.SizeChanged += (_, _) => Fit(); Content = _sv; _g.PreviewKeyDown += async (_, e) => { if (EditColumn < 0 || e.Key is not (Key.Enter or Key.Escape or Key.Tab or Key.Up or Key.Down)) return; e.Handled = true; await Press(e.Key, Keyboard.Modifiers == ModifierKeys.Shift); }; }
    /// <summary>The table is as wide as the box and the last column wraps; with too little room the table can be moved sideways.</summary>
    private void Fit() { int n = _g.ColumnDefinitions.Count; if (n == 0 || _sv.ViewportWidth < 20) return; double sum = 0; for (int c = 0; c < n - 1; c++) sum += _g.ColumnDefinitions[c].ActualWidth; int k = _head.Length - 1; double last = Math.Max(k < _min.Length ? _min[k] : 60, Math.Min(WidestLast, Enumerable.Range(0, _row.Length).Select(r => 8.4 * _t[r, k].Text.Length + 24).Append(8 * _head[^1].Length + 24).Max())), want = Math.Max(_sv.ViewportWidth, Math.Ceiling(sum + last)); if (Math.Abs((double.IsNaN(_g.Width) ? 0 : _g.Width) - want) > .5) _g.Width = want; }
    // ------------------------------------------------------------ the Delete key
    /// <summary>Removes a row for the Delete key, the same as the button with the waste bin does. Returns whether it is gone now; false also when a question comes first. Null: the rows of this table are results that cannot be removed.</summary>
    public Func<int, bool>? Remove { get; set; } private static WeakReference<ResultTable>? _used;
    /// <summary>Removes the selected row; the next one on the screen is selected then, so the key can be pressed again.</summary>
    public bool Delete()
    {
        if (Remove == null || Selected < 0 || Selected >= _last.Length || EditColumn >= 0) return false; int gone = Selected, at = Array.IndexOf(_order, gone), next = at + 1 < _order.Length ? _order[at + 1] : at > 0 ? _order[at - 1] : -1; TakeFocus(); if (!Remove(gone)) return true; if (next > gone) next--; if (next >= Rows) next = Rows - 1; Select(next); Picked?.Invoke(next); return true;
    }
    /// <summary>Another list is used now: Delete is not for this kind of table any more.</summary>
    public static void Forget() => _used = null;
    /// <summary>Delete works in every window for the table where a row was selected last, also when a button has the keyboard meanwhile. In a text field and in a list it belongs to these.</summary>
    internal static void DeleteKey() => EventManager.RegisterClassHandler(typeof(Window), Keyboard.KeyDownEvent, new KeyEventHandler((s, e) =>
    {
        if (e.Handled || e.Key != Key.Delete || Keyboard.Modifiers != ModifierKeys.None || Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase or ListBoxItem or MenuItem || _used == null || !_used.TryGetTarget(out var t) || !t.IsVisible || !ReferenceEquals(Window.GetWindow(t), s)) return; if (t.Delete()) e.Handled = true;
    }));
    /// <summary>Gives the table the keyboard, so that Delete works for the selected row and not in a text box.</summary>
    public void TakeFocus() { _used = new(this); _sv.Focus(); }
    public void Set(string[] head, IReadOnlyList<string[]> rows, IReadOnlyList<string?>? brushes = null, IReadOnlyList<RowMark>? marks = null)
    {
        int off = marks == null ? 0 : 1; if (off != _off) { _off = off; _head = []; }
        _empty.Visibility = rows.Count == 0 && _empty.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed; bool other = head.Length != _head.Length; if (rows.Count != _row.Length || other) Build(head, rows.Count); if (!head.SequenceEqual(_head)) _head = [.. head]; if (_by >= 0) { int now = Array.IndexOf(_head, _byName); if (now >= 0) _by = now; else if (other && _last.Length > 0) _by = -1; else if (_by < _head.Length) _byName = _head[_by]; else _by = -1; } Titles();
        _last = [.. rows]; _brush = brushes?.ToArray(); _given = marks == null ? [] : [.. marks]; if (Selected >= rows.Count) Selected = -1; if (Selected < 0) _more.Clear(); else _more.RemoveWhere(r => r >= rows.Count); if (EditRow >= rows.Count) Leave(); Fill(); Dispatcher.BeginInvoke(Fit, System.Windows.Threading.DispatcherPriority.Loaded);
    }
    private RowMark[] _given = [];
    /// <summary>Writes the rows in their order.</summary>
    private void Fill()
    {
        _order = TableSort.Order(_last, _by, _down, Group); if (_off > 0 && _given.Length == _order.Length) { RowMark[] marks = [.. _order.Select(r => _given[r])]; _own = true; for (int r = 0; r < marks.Length; r++) { _on[r].Visibility = marks[r].Fixed ? Visibility.Hidden : Visibility.Visible; if (_on[r].IsChecked != marks[r].On) _on[r].IsChecked = marks[r].On; if (r >= _marks.Length || _marks[r].Color != marks[r].Color || _chip[r].Background == null) { _chip[r].Visibility = marks[r].Color.Length > 0 ? Visibility.Visible : Visibility.Collapsed; if (marks[r].Color.Length > 0) _chip[r].Background = UiKit.HexBrush(marks[r].Color); } System.Windows.Automation.AutomationProperties.SetName(_on[r], "Show " + marks[r].Name); System.Windows.Automation.AutomationProperties.SetName(_chip[r], "Color of " + marks[r].Name); } _own = false; _marks = marks; }
        for (int r = 0; r < _order.Length; r++) { var row = _last[_order[r]]; for (int c = 0; c < _head.Length; c++) { string s = c < row.Length ? row[c] : ""; if (_t[r, c].Text != s) _t[r, c].Text = s; } } Place(); Paint();
    }
    private void Build(string[] head, int n)
    {
        Leave(); _g.Children.Clear(); _g.ColumnDefinitions.Clear(); _g.RowDefinitions.Clear(); _head = [.. head]; _t = new TextBlock[n, head.Length]; _row = new Border[n]; _on = new CheckBox[_off * n]; _chip = new Button[_off * n]; _marks = []; if (_off > 0) _g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); for (int c = 0; c < head.Length; c++) _g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, c == head.Length - 1 ? GridUnitType.Star : GridUnitType.Auto), MinWidth = c < _min.Length ? _min[c] : 60 }); for (int r = 0; r <= n; r++) _g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (int c = 0; c < head.Length; c++) { var h = new TextBlock { Text = head[c], FontSize = 12.5, FontWeight = FontWeights.SemiBold, Padding = new Thickness(8, 1, 10, 4), Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = "Click: sorts by this column. Once more: the other way round. A third time: the normal order.\nLines: Ctrl or Shift and a click selects several of them, Ctrl+C copies them." }; int col = c; h.MouseLeftButtonDown += (_, e) => { e.Handled = true; TakeFocus(); SortBy(col); }; h.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary"); Grid.SetColumn(h, c + _off); _g.Children.Add(h); }
        for (int r = 0; r < n; r++)
        {
            int k = r; var b = new Border { CornerRadius = new CornerRadius(4), Background = Brushes.Transparent }; b.MouseEnter += (_, _) => { if (!Chosen(Row(k))) b.SetResourceReference(Border.BackgroundProperty, "CardBorder"); }; b.MouseLeave += (_, _) => { if (!Chosen(Row(k))) b.Background = Brushes.Transparent; }; b.MouseLeftButtonDown += (_, e) => { if (Keyboard.Modifiers is ModifierKeys.Control or ModifierKeys.Shift) { e.Handled = true; TakeFocus(); More(Row(k), Keyboard.Modifiers == ModifierKeys.Shift); } else if (CellAt(e.GetPosition(_g).X) is >= 0 and var c) { e.Handled = true; TakeFocus(); Edit(Row(k), c); } else Click(Row(k), e.ClickCount); }; if (_boxes.Count > 0) { b.MouseMove += (_, e) => Hover(k, CellAt(e.GetPosition(_g).X), b); b.MouseLeave += (_, _) => _frame.Visibility = Visibility.Collapsed; } Grid.SetRow(b, r + 1); Grid.SetColumn(b, _off); Grid.SetColumnSpan(b, head.Length); _g.Children.Add(b); _row[r] = b; b.MouseRightButtonUp += (_, e) => { e.Handled = true; int m = Row(k); if (MenuAsked == null) { TakeFocus(); if (!Chosen(m)) { Select(m); Picked?.Invoke(m); } var menu = CopyMenu(); menu.PlacementTarget = b; menu.IsOpen = true; return; } Select(m); Picked?.Invoke(m); MenuAsked(m); };
            if (_off > 0)
            {
                var on = _on[r] = new CheckBox { MinWidth = 0, MinHeight = 0, Padding = new Thickness(0), VerticalAlignment = VerticalAlignment.Center, Focusable = false, ToolTip = MarkTip }; on.Checked += (_, _) => { if (!_own) Checked?.Invoke(Row(k), true); }; on.Unchecked += (_, _) => { if (!_own) Checked?.Invoke(Row(k), false); };
                var chip = _chip[r] = new Button { Template = ChipTemplate, Width = 16, Height = 16, MinWidth = 0, MinHeight = 0, Focusable = false, Cursor = Cursors.Hand, Margin = new Thickness(4, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center, ToolTip = "Color: click to choose another one" }; chip.Click += (_, _) => ColorAsked?.Invoke(Row(k), chip); var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 0, 2, 0) }; p.Children.Add(on); p.Children.Add(chip); Grid.SetRow(p, r + 1); _g.Children.Add(p);
            }
            for (int c = 0; c < head.Length; c++) { var t = new TextBlock { FontSize = 13.5, Margin = new Thickness(8, 3, 10, 4), IsHitTestVisible = false, TextWrapping = c == head.Length - 1 ? TextWrapping.Wrap : TextWrapping.NoWrap }; _t[r, c] = t; Grid.SetRow(t, r + 1); Grid.SetColumn(t, c + _off); _g.Children.Add(t); }
        }
        if (_boxes.Count == 0) return; _frame.Visibility = Visibility.Collapsed; _g.Children.Add(_frame); foreach (var q in _boxes.Values) _g.Children.Add(q);
    }
    private static ControlTemplate? _chipT;
    private static ControlTemplate ChipTemplate { get { if (_chipT != null) return _chipT; var b = new FrameworkElementFactory(typeof(Border)); b.SetValue(Border.CornerRadiusProperty, new CornerRadius(4)); b.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding(nameof(Background)) { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent }); return _chipT = new ControlTemplate(typeof(Button)) { VisualTree = b }; } }
    /// <summary>A click with the left button on a row. One click on the selected row takes the selection away, as in every list of the program.</summary>
    public void Click(int row, int count) { TakeFocus(); if (count == 1 && row == Selected && _more.Count == 0) { Select(-1); Picked?.Invoke(-1); return; } _more.Clear(); Select(row); Picked?.Invoke(row); if (count == 2) Opened?.Invoke(row); }
    public void Select(int r) { if (r != Selected) _more.Clear(); Selected = r; Paint(); }
    // ------------------------------------------------------------ several rows, to copy them
    /// <summary>The rows that are selected together with <see cref="Selected"/>, by Ctrl or Shift and a click. They are only there to be copied.</summary>
    private readonly HashSet<int> _more = []; private bool Chosen(int r) => r >= 0 && (r == Selected || _more.Contains(r));
    /// <summary>All selected rows, in the order on the screen.</summary>
    public int[] SelectedRows => [.. _order.Where(Chosen)];
    /// <summary>A click with Ctrl adds a row or takes it away, a click with Shift selects all rows up to this one.</summary>
    public void More(int row, bool upTo)
    {
        if (Selected < 0) { Select(row); Picked?.Invoke(row); return; }
        if (upTo) { int a = Array.IndexOf(_order, Selected), b = Array.IndexOf(_order, row); _more.Clear(); for (int i = Math.Min(a, b); i <= Math.Max(a, b); i++) if (i >= 0 && _order[i] != Selected) _more.Add(_order[i]); }
        else if (row == Selected) { int next = _more.Count > 0 ? _order.First(_more.Contains) : -1; _more.Remove(next); Selected = next; Paint(); Picked?.Invoke(next); return; }
        else if (!_more.Remove(row)) _more.Add(row);
        Paint();
    }
    public void SelectAll() { if (_order.Length == 0) return; if (Selected < 0) { Selected = _order[0]; Picked?.Invoke(Selected); } foreach (int r in _order) if (r != Selected) _more.Add(r); Paint(); }
    /// <summary>The rows as text with tabs, for a spreadsheet or a message.</summary>
    private string TextOf(IEnumerable<int> rows, bool head) => string.Join(Environment.NewLine, (head ? new[] { _head } : []).Concat(rows.Select(r => _last[r])).Select(r => string.Join("\t", r.Select(c => c.Replace("\r", "").Replace('\n', ' '))).TrimEnd('\t')));
    /// <summary>Copies the selected rows; without a selection the whole table with its titles.</summary>
    public void Copy(bool all = false) { if (_last.Length == 0) return; var l = SelectedRows; bool whole = all || l.Length == 0; if (whole) l = _order; Controls.PlotKit.CopyText(TextOf(l, whole)); MainWindow.Say($"{l.Length} {(l.Length == 1 ? "line" : "lines")} copied to the clipboard"); }
    private ContextMenu CopyMenu()
    {
        var m = new ContextMenu(); int n = SelectedRows.Length; void Add(string text, string key, string glyph, Action a) { var i = new MenuItem { Header = text, InputGestureText = key }; if (glyph.Length > 0) i.Icon = UiKit.Glyph(glyph, 14); i.Click += (_, _) => a(); m.Items.Add(i); }
        Add(n > 1 ? $"Copy {n} lines" : "Copy the line", "Ctrl+C", "\uE8C8", () => Copy()); Add("Copy the whole table", "", "", () => Copy(true)); Add("Select all lines", "Ctrl+A", "", SelectAll); return m;
    }
    /// <summary>Scrolls to the selected row, for a table that opens with a selection.</summary>
    public void Reveal() { for (int r = 0; r < _row.Length; r++) if (Row(r) == Selected) _row[r].BringIntoView(); }
    private int Row(int place) => place < _order.Length ? _order[place] : place;
    private void Paint() { for (int r = 0; r < _row.Length; r++) { bool on = Chosen(Row(r)); if (on) _row[r].SetResourceReference(Border.BackgroundProperty, "AccentBrush"); else if (!_row[r].IsMouseOver) _row[r].Background = Brushes.Transparent; else _row[r].SetResourceReference(Border.BackgroundProperty, "CardBorder"); for (int c = 0; c < _head.Length; c++) if (on) _t[r, c].Foreground = Brushes.White; else _t[r, c].SetResourceReference(TextBlock.ForegroundProperty, _brush?.ElementAtOrDefault(Row(r)) ?? "TextPrimary"); } }
    public string Csv() => _last.Length == 0 ? "" : string.Join("\r\n", new[] { _head }.Concat(_order.Select(r => _last[r])).Select(r => string.Join(",", r.Select(c => c.Replace('−', '-').Replace("\n", ", ")).Select(c => c.Contains(',') || c.Contains('"') ? "\"" + c.Replace("\"", "\"\"") + "\"" : c)))) + "\r\n";
    /// <summary>The table as it is on the screen, for a report; null when it is empty.</summary>
    public ReportTable? Report(string title) => _last.Length == 0 ? null : new(title, [.. _head], [.. _order.Select(r => _last[r])], _brush == null ? null : [.. _order.Select(r => r < _brush.Length && _brush[r] is { } b ? ReportWindow.ColorOf(b) : "")], _given.Length == 0 ? null : [.. _order.Select(r => r < _given.Length && _given[r].On && _given[r].Color.Length > 0 ? PlotKit.ForTheme(_given[r].Color) : "")]);
    public int Rows => _last.Length; public string Cell(int r, int c) => _last[r][c];
}

/// <summary>The card under a plot with several tables; it can be made smaller to only its title line.</summary>
public sealed class LowerBox : Border
{
    private readonly ContentControl _host = new() { Focusable = false }; private readonly FrameworkElement?[] _made; private readonly Func<FrameworkElement>[] _make; private readonly Action<int> _set; private readonly List<System.Windows.Controls.Primitives.ToggleButton> _choice = []; private readonly StackPanel _tools = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(6, -3, -5, -3) }; public int Index { get; private set; }
    /// <summary>The table of the open view, for the export button.</summary>
    public Func<string>? Csv { get; set; } /// <summary>Only the title line, because the window is too small for the table.</summary>
    public void Small(bool on) { bool want = !on && _open(); if ((_host.Visibility == Visibility.Visible) != want) _host.Visibility = want ? Visibility.Visible : Visibility.Collapsed; }
    private readonly Func<bool> _open; private Action<bool>? _fold;
    /// <summary>Opens the box with this view.</summary>
    public void Open(int i) { Go(i); if (_host.Visibility != Visibility.Visible) _fold?.Invoke(true); }
    public LowerBox(int now, Action<int> set, Func<bool> open, Action<bool> setOpen, params (string Name, string Tip, Func<FrameworkElement> Make)[] views)
    {
        Style = UiKit.Style("Card"); Padding = new Thickness(12, 8, 12, 10); Margin = new Thickness(0); _set = set; _open = open; _make = [.. views.Select(v => v.Make)]; _made = new FrameworkElement?[views.Length]; Index = Math.Clamp(now, 0, views.Length - 1); var head = new DockPanel { MinHeight = 30 }; System.Windows.Controls.Primitives.ToggleButton? fold = null; void Fold(bool on) { fold!.IsChecked = on; setOpen(on); _host.Visibility = on ? Visibility.Visible : Visibility.Collapsed; Folded?.Invoke(on); }
        // a click on a name opens the section when it is minimized, and a click on the name of the open table minimizes it
        _fold = Fold; var choice = PlotTools.Choice(Index, i => { if (i == Index && IsUnfolded) Fold(false); else Open(i); }, [.. views.Select(v => (v.Name, v.Tip))]); _choice.AddRange(choice.Children.OfType<System.Windows.Controls.Primitives.ToggleButton>());
        fold = UiKit.Toggle("\uE70D", "Show or hide the table under the plot", open(), Fold).Help("tables"); _tools.Children.Add(PlotTools.Export("Table", () => Csv?.Invoke() ?? "", null)); _tools.Children.Add(fold); DockPanel.SetDock(_tools, Dock.Right); head.Children.Add(_tools); head.Children.Add(choice); choice.HorizontalAlignment = HorizontalAlignment.Left; _host.Margin = new Thickness(0, 8, 0, 0); _host.Visibility = open() ? Visibility.Visible : Visibility.Collapsed;
        var d = new DockPanel(); DockPanel.SetDock(head, Dock.Top); d.Children.Add(head); d.Children.Add(_host); Child = d; Loaded += (_, _) => { if (_host.Content == null) Go(Index); };
    }
    /// <summary>The open view.</summary>
    public object? Shown => IsUnfolded ? _host.Content : null;
    /// <summary>Puts buttons before the export button in the title line.</summary>
    public void Tool(UIElement e) => _tools.Children.Insert(0, e);
    public event Action<bool>? Folded; /// <summary>The table is visible (tests).</summary>
    public bool IsUnfolded => _host.Visibility == Visibility.Visible; public IReadOnlyList<System.Windows.Controls.Primitives.ToggleButton> Names => _choice;
    public void Go(int i) { Index = i; for (int k = 0; k < _choice.Count; k++) _choice[k].IsChecked = k == i; _host.Content = _made[i] ??= _make[i](); _set(i); }
    /// <summary>Settings at the left, table at the right.</summary>
    public static FrameworkElement Split(FrameworkElement settings, FrameworkElement table, double width = 300) { var g = new Grid(); g.ColumnDefinitions.Add(new() { Width = new GridLength(width) }); g.ColumnDefinitions.Add(new() { Width = new GridLength(18) }); g.ColumnDefinitions.Add(new()); var side = UiKit.Side(settings, false, false, 9); side.Margin = new Thickness(0, 0, -9, 0); Grid.SetColumn(table, 2); g.Children.Add(side); g.Children.Add(table); return g; }
    /// <summary>A page with a plot above and this box below, with a movable border.</summary>
    public static Grid Under(FrameworkElement plot, LowerBox low, Func<double> height, Action<double> set, Func<bool> open)
    {
        // the plot keeps at least 300 px: in a small window the table gets lower, and then only its title line is left (until the user opens it)
        const double keep = 300, least = 110; bool forced = false; var g = new Grid(); var r = new RowDefinition(); void Rows() { double room = g.ActualHeight > 0 ? g.ActualHeight - 8 - keep : double.PositiveInfinity; bool on = open() && (room >= least || forced); low.Small(!on); var h = on ? new GridLength(Math.Max(least, Math.Min(height(), Math.Max(least, room)))) : GridLength.Auto; if (r.Height != h) r.Height = h; r.MinHeight = on ? least : 0; } g.SizeChanged += (_, e) => { if (e.HeightChanged) { if (g.ActualHeight - 8 - keep >= least) forced = false; Rows(); } };
        g.RowDefinitions.Add(new RowDefinition { MinHeight = 150 }); g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) }); g.RowDefinitions.Add(r); Rows(); g.Children.Add(plot); Grid.SetRow(low, 2); g.Children.Add(low);
        var s = new GridSplitter { Height = 8, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Center, Background = Brushes.Transparent, Focusable = false, ResizeDirection = GridResizeDirection.Rows, ResizeBehavior = GridResizeBehavior.PreviousAndNext, ToolTip = "Drag: another height" }; ToolTipService.SetInitialShowDelay(s, 900); Grid.SetRow(s, 1); g.Children.Add(s); s.DragCompleted += (_, _) => { if (open()) set(r.ActualHeight); }; low.Folded += on => { forced = on; Rows(); s.IsEnabled = on; }; s.IsEnabled = open(); return g;
    }
}
