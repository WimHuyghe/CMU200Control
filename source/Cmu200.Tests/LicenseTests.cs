// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Runtime.CompilerServices;
using Xunit;

namespace Cmu200.Tests;

/// <summary>Every file of the source tells its license, also when it is copied out of the project.</summary>
public class LicenseTests
{
    private static string Source([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, ".."));

    [Fact] public void Every_source_file_names_the_license()
    {
        string root = Source(); if (!Directory.Exists(root)) return; // the tests can run on another computer than the one that built them
        string[] kinds = [".cs", ".xaml", ".csproj", ".props", ".slnx", ".py", ".html", ".txt"]; char s = Path.DirectorySeparatorChar;
        var files = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Where(f => kinds.Contains(Path.GetExtension(f)) && !f.Contains($"{s}bin{s}") && !f.Contains($"{s}obj{s}")).ToList();
        Assert.True(files.Count > 100, $"{files.Count} files in {root}");
        var without = files.Where(f => { string top = string.Concat(File.ReadLines(f).Take(8)); return !top.Contains("SPDX-License-Identifier: MIT") || !top.Contains("Copyright (c)"); }).Select(f => Path.GetRelativePath(root, f)).ToList();
        Assert.True(without.Count == 0, "Without the license: " + string.Join(", ", without)); Assert.StartsWith("MIT License", File.ReadAllText(Path.Combine(root, "..", "LICENSE")));
    }
}
