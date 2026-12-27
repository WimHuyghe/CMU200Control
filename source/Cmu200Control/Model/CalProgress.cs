// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

namespace Cmu200.App.Model;

/// <summary>One curve of a reference: the level at the input against that of the generator in dB, NaN = not measured yet. <paramref name="At"/>: its level in dBm, or its frequency in Hz when the level is swept.</summary>
public sealed record CalCurve(double At, double[] X, double[] Y);
/// <summary>A calibration while it is measured, for the plot: so a wrong connection is seen after a few points and not at the end.</summary>
/// <param name="ByLevel">The level is swept at a few frequencies: one curve for each frequency. Otherwise the frequency is swept, with one curve for each level.</param>
/// <param name="Curves">What there is up to now; the last one is being measured.</param><param name="Parts">Number of curves when it is finished.</param><param name="Point">Points of the last curve that are measured.</param>
public sealed record CalProgress(bool ByLevel, IReadOnlyList<CalCurve> Curves, int Parts, int Point, int Points);
