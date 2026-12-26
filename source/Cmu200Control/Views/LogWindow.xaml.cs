// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;

namespace Cmu200.App.Views;

/// <summary>The log of this session (the same lines are written to logs\yyyy-MM-dd.log).</summary>
public partial class LogWindow : Window
{
    public LogWindow()
    {
        InitializeComponent();
        List.ItemsSource = Log.Entries; UiKit.ClickAgainClears(List);
        Log.Entries.CollectionChanged += OnChanged;
        Closed += (_, _) => Log.Entries.CollectionChanged -= OnChanged;
        Loaded += (_, _) => ScrollToEnd();
        List.CommandBindings.Add(new CommandBinding(ApplicationCommands.Copy, (_, _) => CopySelected(), (_, e) => e.CanExecute = List.SelectedItems.Count > 0));
        var copy = new MenuItem { Header = "Copy", InputGestureText = "Ctrl+C", Icon = UiKit.Glyph("\uE8C8", 14) }; copy.Click += (_, _) => CopySelected();
        var text = new MenuItem { Header = "Copy only the text", ToolTip = "Without the time and the kind, for example to look it up" }; text.Click += (_, _) => PlotKit.CopyText(string.Join(Environment.NewLine, Selected().Select(x => x.Message)));
        List.ContextMenu = new ContextMenu { Items = { copy, text } };
    }

    private void OnChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (FollowBox.IsChecked == true) ScrollToEnd();
    }

    private void ScrollToEnd()
    {
        if (Log.Entries.Count > 0) List.ScrollIntoView(Log.Entries[^1]);
    }

    /// <summary>The selected lines, in the order of the list.</summary>
    private IEnumerable<LogEntry> Selected() { var on = List.SelectedItems.Cast<LogEntry>().ToHashSet(); return Log.Entries.Where(on.Contains); }
    private static string Line(LogEntry x) => $"{x.TimeText}  {x.LevelText,-5}  {x.Message}";
    public void CopySelected() { if (List.SelectedItems.Count > 0) PlotKit.CopyText(string.Join(Environment.NewLine, Selected().Select(Line))); }
    private void CopyLines_Click(object sender, RoutedEventArgs e) => CopySelected();
    // while lines are selected the list stays where it is, so that the line that must be copied does not run away
    private void List_SelectionChanged(object sender, SelectionChangedEventArgs e) { CopyLines.IsEnabled = List.SelectedItems.Count > 0; if (List.SelectedItems.Count > 0) FollowBox.IsChecked = false; }
    /// <summary>The right mouse button on a line that is not selected selects it, so the menu is for the line under the mouse.</summary>
    private void Line_RightDown(object sender, MouseButtonEventArgs e) { if (sender is ListBoxItem { IsSelected: false } i) { List.UnselectAll(); i.IsSelected = true; } }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void Clear_Click(object sender, RoutedEventArgs e) { Log.Entries.Clear(); MainWindow.ClearMessage(); }
    private void Folder_Click(object sender, RoutedEventArgs e) => MainWindow.OpenFolder(AppPaths.LogDir);

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        PlotKit.CopyText(string.Join(Environment.NewLine, Log.Entries.Select(Line)));
    }
}
