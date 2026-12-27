// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Reflection;

namespace Cmu200.App.Infrastructure;

/// <summary>
/// The help file (Help.html with its pictures) is embedded in the executable, so every published build is a single exe.
/// When they are opened they are unpacked once per build into %TEMP%\Cmu200Control\&lt;build id&gt; (the browser needs real files).
/// </summary>
public static class EmbeddedFiles
{
    private static readonly object Sync = new();
    private static string? _dir;

    /// <summary>The folder with the unpacked files of this build (unpacked on the first call).</summary>
    public static string Folder
    {
        get
        {
            lock (Sync)
            {
                if (_dir != null) return _dir;
                var asm = Assembly.GetExecutingAssembly();
                // one folder per build: a new version never shows an old help file
                string id = asm.ManifestModule.ModuleVersionId.ToString("N")[..12];
                string dir = Path.Combine(Path.GetTempPath(), "Cmu200Control", id);
                string done = Path.Combine(dir, ".complete");
                if (!File.Exists(done))
                {
                    foreach (var name in asm.GetManifestResourceNames())
                    {
                        if (!name.StartsWith("Help/", StringComparison.Ordinal)) continue;
                        string rel = name.Replace('\\', '/').Replace('/', Path.DirectorySeparatorChar);
                        string file = Path.Combine(dir, rel);
                        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                        using var stored = asm.GetManifestResourceStream(name)!; if (name is "Help/HelpTopics.txt" or "Help/HelpParts.txt") continue; // the texts of "What's this?" are in the help file
                        using Stream src = name == "Help/Help.html" ? new MemoryStream(System.Text.Encoding.UTF8.GetBytes(HelpHtml.Complete(new StreamReader(stored).ReadToEnd()))) : stored;
                        if (File.Exists(file) && new FileInfo(file).Length == src.Length) continue;
                        // via a temporary file: two instances that start together never see a half written file
                        string tmp = $"{file}.{Environment.ProcessId}.tmp";
                        try
                        {
                            using (var dst = File.Create(tmp)) src.CopyTo(dst);
                            File.Move(tmp, file, true);
                        }
                        catch (IOException) { try { File.Delete(tmp); } catch { } }    // the other instance wrote it
                        catch (UnauthorizedAccessException) { try { File.Delete(tmp); } catch { } }
                    }
                    try { File.WriteAllText(done, DateTime.Now.ToString("O")); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // several instances that start at the same moment write it together
                    CleanOldBuilds(Path.GetDirectoryName(dir)!, id);
                }
                return _dir = dir;
            }
        }
    }

    /// <summary>Removes the unpacked files of other builds that were not used for a day (best effort): another build may be running at the same time.</summary>
    private static void CleanOldBuilds(string root, string keep)
    {
        try
        {
            foreach (var d in Directory.GetDirectories(root))
                if (!string.Equals(Path.GetFileName(d), keep, StringComparison.OrdinalIgnoreCase) && Directory.GetLastWriteTime(d) < DateTime.Now.AddDays(-1))
                    try { Directory.Delete(d, true); } catch { /* in use by an older instance */ }
        }
        catch { }
    }

    public static string HelpFile => Path.Combine(Folder, "Help", "Help.html");
    /// <summary>The MIT License of this program, and the licenses of the libraries in it.</summary>
    public static string License => Path.Combine(Folder, "Help", "LICENSE.txt"); public static string Licenses => Path.Combine(Folder, "Help", "THIRD-PARTY-NOTICES.txt");
}
