// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Data;
using Xunit;

namespace Cmu200.Tests;

public class RecordingTests
{
    private static List<RecordedSpectrum> Make(int count, int points)
    {
        var rnd = new Random(1); var a = Enumerable.Range(0, points).Select(i => 1e9 + 1e3 * i).ToArray(); var b = Enumerable.Range(0, points / 2).Select(i => 2e9 + 5e3 * i).ToArray(); var t = new DateTime(2026, 12, 27, 23, 59, 59); return [.. Enumerable.Range(0, count).Select(k => { var x = k < count / 2 ? a : b; return new RecordedSpectrum(t.AddSeconds(.05 * k), x, [.. x.Select((_, i) => i == 7 ? float.NaN : (float)(-90 + 6 * rnd.NextDouble() + (i == 20 ? 70 : 0)))], 1e3, k % 2 == 0); })];
    }
    [Fact] public void A_recording_comes_back_as_it_was()
    {
        var l = Make(200, 1120); using var f = new MemoryStream(); double last = 0; Recording.Write(f, l, "some text", p => last = p); Assert.True(last > .5); f.Position = 0; var r = Recording.Read(f, out string info); Assert.Equal("some text", info); Assert.Equal(l.Count, r.Count); for (int k = 0; k < l.Count; k++) { Assert.Equal(l[k].Time, r[k].Time); Assert.Equal(l[k].X, r[k].X); Assert.Equal((l[k].Rbw, l[k].Peak), (r[k].Rbw, r[k].Peak)); for (int i = 0; i < l[k].Y.Length; i++) if (float.IsNaN(l[k].Y[i])) Assert.True(float.IsNaN(r[k].Y[i])); else Assert.InRange(r[k].Y[i] - l[k].Y[i], -.0051f, .0051f); }
        Assert.Same(r[0].X, r[99].X); Assert.Same(r[100].X, r[199].X); Assert.True(f.Length < 1.8 * l.Sum(m => m.Y.Length), $"{f.Length} bytes");
    }
    [Fact] public void Damaged_and_other_files_are_refused_with_a_reason()
    {
        using var f = new MemoryStream(); Recording.Write(f, Make(50, 300), ""); byte[] all = f.ToArray(); string Why(byte[] b, long most = long.MaxValue) => Assert.Throws<InvalidDataException>(() => Recording.Read(new MemoryStream(b), out _, most)).Message;
        Assert.Contains("not a recording", Why([])); Assert.Contains("not a recording", Why("Frequency,Level\n1,2\n"u8.ToArray())); Assert.Contains("not a recording", Why(all[..10])); Assert.Contains("64-bit", Why(all, 1000)); byte[] newer = [.. all]; newer[15] = 9; Assert.Contains("newer", Why(newer)); Assert.InRange(Recording.Read(new MemoryStream(all[..(all.Length * 3 / 4)]), out _).Count, 1, 49); // cut off: the first part is there
        using var none = new MemoryStream(); Recording.Write(none, [], ""); Assert.Contains("empty", Why(none.ToArray()));
    }
}
