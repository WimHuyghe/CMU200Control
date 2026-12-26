// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Reflection;

namespace Cmu200.App.Infrastructure;

/// <summary>All application folders live next to the executable (portable application).</summary>
public static class AppPaths
{
    /// <summary>Overridden by the self test / screenshot mode so that they never touch the real data.</summary>
    public static string? BaseDirOverride { get; set; }

    public static string BaseDir => BaseDirOverride ?? AppContext.BaseDirectory;

    /// <summary>The settings of this copy and saved set-ups.</summary>
    public static string SettingsDir => Ensure(Path.Combine(BaseDir, "Settings"));
    public static string SettingsFile => Path.Combine(SettingsDir, "settings.json");

    /// <summary>Exports, frames and pictures.</summary>
    public static string DataDir => Ensure(Path.Combine(BaseDir, "Data"));

    /// <summary>Daily log files of the application (yyyy-MM-dd.log) and the crash log.</summary>
    public static string LogDir => Ensure(Path.Combine(BaseDir, "logs"));

    public static string HelpFile
    {
        get
        {
            string local = Path.Combine(AppContext.BaseDirectory, "Help", "Help.html");
            return File.Exists(local) ? local : EmbeddedFiles.HelpFile;
        }
    }

    public static string Ensure(string dir)
    {
        try { Directory.CreateDirectory(dir); } catch { /* reported when the file is used */ }
        return dir;
    }
}

/// <summary>Application name, version and links (shown in the About screen).</summary>
public static class AppInfo
{
    public const string Name = "CMU 200 Control";
    public const string ShortName = "CMU 200 Control";
    public const string Subtitle = "Spectrum analyzer, power meter, signal generator and frequency response analyzer with the R&S CMU 200";
    public const string Author = "Wim Huyghe";

    public static string VersionText
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0);
            return $"v{v.Major}.{v.Minor:00}";
        }
    }
}
