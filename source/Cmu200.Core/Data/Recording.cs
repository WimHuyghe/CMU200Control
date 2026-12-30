// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO.Compression;
using System.Text;

namespace Cmu200.Core.Data;

/// <summary>One spectrum of a recording. <paramref name="Peak"/>: measured with the peak detector.</summary>
public sealed record RecordedSpectrum(DateTime Time, double[] X, float[] Y, double Rbw, bool Peak);

/// <summary>
/// A file with many spectra and their times. The levels are kept in steps of 0.01 dB as differences between neighbors, and the whole is compressed: about 1.5 bytes for a point. Little-endian; the text at the start tells what it is.
/// </summary>
public static class Recording
{
    public const string Extension = ".spectra"; private const string Magic = "CMU200 spectra"; private const int Version = 1; private const short None = short.MinValue;
    /// <param name="info">A text that stays with the recording, for example the settings.</param><param name="progress">0 to 1.</param>
    public static void Write(Stream file, IReadOnlyList<RecordedSpectrum> l, string info, Action<double>? progress = null, CancellationToken stop = default)
    {
        using (var head = new BinaryWriter(file, Encoding.UTF8, true)) { head.Write(Magic); head.Write(Version); head.Write(info); head.Write(l.Count); head.Write(l.Sum(m => (long)m.Y.Length)); }
        using var zip = new GZipStream(file, CompressionLevel.Fastest, true); using var w = new BinaryWriter(new BufferedStream(zip, 1 << 16), Encoding.UTF8); double[] axis = []; byte[] bytes = []; for (int k = 0; k < l.Count; k++)
        {
            stop.ThrowIfCancellationRequested(); var m = l[k]; if (m.X.Length != m.Y.Length) throw new InvalidDataException("A spectrum has not the same number of frequencies and levels."); bool same = ReferenceEquals(axis, m.X) || axis.AsSpan().SequenceEqual(m.X); w.Write((byte)((same ? 0 : 1) | (m.Peak ? 2 : 0))); w.Write(m.Time.Ticks); w.Write(m.Rbw); if (!same) { axis = m.X; w.Write(axis.Length); foreach (double x in axis) w.Write(x); }
            // first all low bytes, then all high ones, which are nearly always the same: so the file becomes small
            int n = m.Y.Length; if (bytes.Length < 2 * n) bytes = new byte[2 * n]; short was = 0; for (int i = 0; i < n; i++) { float y = m.Y[i]; short v = float.IsFinite(y) ? (short)Math.Clamp(MathF.Round(y * 100), -32000, 32000) : None; int d = v - was; was = v; bytes[i] = (byte)d; bytes[n + i] = (byte)(d >> 8); } w.Write(bytes, 0, 2 * n); if ((k & 63) == 0) progress?.Invoke((double)k / l.Count);
        }
    }
    /// <param name="most">Most points of all spectra together that fit in the memory.</param>
    public static List<RecordedSpectrum> Read(Stream file, out string info, long most = long.MaxValue, Action<double>? progress = null, CancellationToken stop = default)
    {
        int count; long points; try
        {
            using var head = new BinaryReader(file, Encoding.UTF8, true); if (head.ReadByte() != Magic.Length || Encoding.ASCII.GetString(head.ReadBytes(Magic.Length)) != Magic) throw new InvalidDataException("This file is not a recording of spectra."); int version = head.ReadInt32(); if (version > Version) throw new InvalidDataException("This recording was made by a newer version of the program."); info = head.ReadString(); count = head.ReadInt32(); points = head.ReadInt64();
        }
        catch (EndOfStreamException) { throw new InvalidDataException("This file is not a recording of spectra."); }
        if (count < 1 || points < 1) throw new InvalidDataException("The recording is empty."); if (points > most) throw new InvalidDataException("This recording is too large for the memory of the 32-bit program: use the 64-bit version."); var l = new List<RecordedSpectrum>(Math.Min(count, 100000)); double[] axis = []; try
        {
            using var zip = new GZipStream(file, CompressionMode.Decompress, true); using var r = new BinaryReader(new BufferedStream(zip, 1 << 16), Encoding.UTF8); for (int k = 0; k < count; k++)
            {
                stop.ThrowIfCancellationRequested(); int flags = r.ReadByte(); long ticks = r.ReadInt64(); if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks) throw new InvalidDataException("The recording is damaged."); double rbw = r.ReadDouble(); if ((flags & 1) != 0) { int n = r.ReadInt32(); if (n is < 2 or > 1_000_000) throw new InvalidDataException("The recording is damaged."); axis = new double[n]; for (int i = 0; i < n; i++) { axis[i] = r.ReadDouble(); if (!double.IsFinite(axis[i]) || i > 0 && axis[i] < axis[i - 1]) throw new InvalidDataException("The recording is damaged."); } } if (axis.Length == 0) throw new InvalidDataException("The recording is damaged.");
                var y = new float[axis.Length]; byte[] b = r.ReadBytes(2 * y.Length); if (b.Length < 2 * y.Length) throw new EndOfStreamException(); short was = 0; for (int i = 0; i < y.Length; i++) { was = unchecked((short)(was + (b[i] | b[y.Length + i] << 8))); y[i] = was == None ? float.NaN : was / 100f; } l.Add(new(new DateTime(ticks), axis, y, rbw, (flags & 2) != 0)); if ((k & 63) == 0) progress?.Invoke((double)k / count);
            }
        }
        catch (EndOfStreamException) { if (l.Count == 0) throw new InvalidDataException("The recording is damaged."); /* the file was cut off: what is there can be used */ }
        return l;
    }
}
