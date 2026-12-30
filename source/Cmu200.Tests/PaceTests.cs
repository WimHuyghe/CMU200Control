// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT
using Cmu200.Core.Measure;
using Xunit;

namespace Cmu200.Tests;

public class PaceTests
{
    [Theory, InlineData(12), InlineData(75), InlineData(228), InlineData(1000), InlineData(3100), InlineData(12000)] public void The_rate_is_right_for_fast_and_slow_results(double every)
    {
        var p = new Pace(); Assert.True(double.IsNaN(p.Rate(0))); double t = 500; p.Came(t); Assert.True(double.IsNaN(p.Rate(t + 5))); for (int k = 0; k < 60; k++) { t += every; p.Came(t); foreach (double later in new[] { 0, .3, .99 }) Assert.Equal(1000 / every, p.Rate(t + later * every), 6); }
        double was = p.Rate(t); foreach (double late in new[] { 2.0, 5, 20 }) { double now = p.Rate(t + late * every); Assert.True(now < was, $"{now} after {was}"); was = now; }
    }
    [Fact] public void Uneven_results_and_a_change_of_the_speed()
    {
        var p = new Pace(); var r = new Random(3); double t = 0; for (int k = 0; k < 300; k++) { t = 100 * k + 40 * r.NextDouble(); p.Came(t); if (k > 30) Assert.InRange(p.Rate(t), 9.8, 10.2); } for (int k = 0; k < 20; k++) p.Came(t += 400); Assert.InRange(p.Rate(t), 2.45, 2.55); p.Reset(); Assert.True(double.IsNaN(p.Rate(t)));
    }
    [Fact] public void Times_are_the_average_of_the_last_seconds() { var p = new Pace(); for (int k = 0; k < 50; k++) p.Took("a", 100, k * 100); for (int k = 50; k < 100; k++) p.Took("a", 20, k * 100); Assert.Equal(20, p.Time("a"), 6); Assert.True(double.IsNaN(p.Time("b"))); }
}
