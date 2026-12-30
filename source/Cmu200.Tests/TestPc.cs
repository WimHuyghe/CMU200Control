// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT
using Xunit;

namespace Cmu200.Tests;

/// <summary>The computers of GitHub are slower and do more at the same time: the tests that measure a time give them more of it.</summary>
internal static class TestPc { public static readonly double Slow = Environment.GetEnvironmentVariable("CI") != null ? 6 : 1; }

/// <summary>Tests that measure a time or stop something after a time: one by one, after all other tests. Beside the calculations of the others their timers come seconds late on a computer with few cores.</summary>
[CollectionDefinition(Name, DisableParallelization = true)] public class TimeTests { public const string Name = "Time"; }
