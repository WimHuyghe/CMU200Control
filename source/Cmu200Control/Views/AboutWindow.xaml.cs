// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Windows;
using Cmu200.App.Infrastructure;

namespace Cmu200.App.Views;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        VersionText.Text = $"Version {AppInfo.VersionText}";
        CopyrightText.Text = $"© 2026 {AppInfo.Author}  –  MIT license";
    }
    private void OnLicense(object sender, RoutedEventArgs e) => Open(EmbeddedFiles.License);
    private void OnLicenses(object sender, RoutedEventArgs e) => Open(EmbeddedFiles.Licenses);
    private static void Open(string file) { try { Process.Start(new ProcessStartInfo(file) { UseShellExecute = true }); } catch (Exception ex) { MainWindow.Say("The license could not be opened: " + ex.Message, true); } }
}
