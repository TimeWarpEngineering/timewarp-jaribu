#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Tests for TerminalSink tabular output formatting via TestTerminal
#endregion

#region Design
// Naming convention: SUT_Action_Given_Should_Result
// - Namespace = SUT (TerminalSink_)
// - Class = Action + Given (TabularOutput_Given_)
// - Method = Given condition + Should + Result
// Full test name: TerminalSink_.TabularOutput_Given_.MixedResults_Should_RenderTableStructure
//
// Uses TestTerminal (in-memory terminal) and mock TestNodeInfo/TestRunStats
// to verify TerminalSink.OnRunCompletedAsync output formatting directly.

// Verify table borders (rounded style)
// Verify column headers
// Verify test names are formatted (PascalCase to spaces)
// Verify status text
// Verify summary totals
// Should contain truncation indicator
// Should NOT contain the full message
// Check for ANSI color codes (32=green, 31=red, 33=yellow)
// Should contain formatted durations with 's' suffix
// Should still render table structure
// Should show Total: 0
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TerminalSink_
{
  [TestTag("Output")]
  public class TabularOutput_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<TabularOutput_Given_>();

    [Proves(typeof(TerminalSink), nameof(TerminalSink.OnRunCompletedAsync))]
    public static async Task MixedResults_Should_RenderTableStructure()
    {
      using TimeWarp.Terminal.TestTerminal testTerminal = new();
      using TerminalSink terminalSink = new(testTerminal);

      List<TestNodeInfo> results =
      [
        new("NS.Class.PassingTest", "PassingTest", TestNodeState.Passed, TimeSpan.FromMilliseconds(150)),
        new("NS.Class.FailingTest", "FailingTest", TestNodeState.Failed, TimeSpan.FromMilliseconds(250), Exception: new ArgumentException("Invalid value"), Message: "ArgumentException: Invalid value"),
        new("NS.Class.SkippedTest", "SkippedTest", TestNodeState.Skipped, TimeSpan.Zero, Message: "Not implemented yet")
      ];

      TestRunStats testRunStats = new(
        "TestClass",
        DateTimeOffset.Now,
        TimeSpan.FromMilliseconds(400),
        PassedCount: 1,
        FailedCount: 1,
        SkippedCount: 1
      );

      await terminalSink.OnRunCompletedAsync(testRunStats, results);

      string output = testTerminal.Output;

      output.ShouldContain("╭");
      output.ShouldContain("╰");

      output.ShouldContain("Test");
      output.ShouldContain("Status");
      output.ShouldContain("Duration");
      output.ShouldContain("Message");

      output.ShouldContain("Passing Test");
      output.ShouldContain("Failing Test");
      output.ShouldContain("Skipped Test");

      output.ShouldContain("Pass");
      output.ShouldContain("Fail");
      output.ShouldContain("Skip");

      output.ShouldContain("Total:");
      output.ShouldContain("Passed:");
      output.ShouldContain("Failed:");
      output.ShouldContain("Skipped:");
    }

    [Proves(typeof(TerminalSink), nameof(TerminalSink.OnRunCompletedAsync))]
    public static async Task LongMessage_Should_Truncate()
    {
      using TimeWarp.Terminal.TestTerminal testTerminal = new();
      using TerminalSink terminalSink = new(testTerminal, maxMessageWidth: 30);

      string longMessage = "This is a very long error message that should be truncated because it exceeds the maximum width limit";

      List<TestNodeInfo> results =
      [
        new("NS.Class.LongMessageTest", "LongMessageTest", TestNodeState.Failed, TimeSpan.FromMilliseconds(100), Message: longMessage)
      ];

      TestRunStats testRunStats = new(
        "TestClass",
        DateTimeOffset.Now,
        TimeSpan.FromMilliseconds(100),
        PassedCount: 0,
        FailedCount: 1,
        SkippedCount: 0
      );

      await terminalSink.OnRunCompletedAsync(testRunStats, results);

      string output = testTerminal.Output;

      output.ShouldContain("...");

      output.ShouldNotContain("maximum width limit");
    }

    [Proves(typeof(TerminalSink), nameof(TerminalSink.OnRunCompletedAsync))]
    public static async Task MixedResults_Should_ContainAnsiColorCodes()
    {
      using TimeWarp.Terminal.TestTerminal testTerminal = new();
      using TerminalSink terminalSink = new(testTerminal);

      List<TestNodeInfo> results =
      [
        new("NS.Class.GreenTest", "GreenTest", TestNodeState.Passed, TimeSpan.FromMilliseconds(50)),
        new("NS.Class.RedTest", "RedTest", TestNodeState.Failed, TimeSpan.FromMilliseconds(50), Message: "Error"),
        new("NS.Class.YellowTest", "YellowTest", TestNodeState.Skipped, TimeSpan.Zero, Message: "Skipped")
      ];

      TestRunStats testRunStats = new(
        "ColorTest",
        DateTimeOffset.Now,
        TimeSpan.FromMilliseconds(100),
        PassedCount: 1,
        FailedCount: 1,
        SkippedCount: 1
      );

      await terminalSink.OnRunCompletedAsync(testRunStats, results);

      string output = testTerminal.Output;

      (output.Contains("\u001b[32m") || output.Contains("[32m")).ShouldBeTrue();
      (output.Contains("\u001b[31m") || output.Contains("[31m")).ShouldBeTrue();
      (output.Contains("\u001b[33m") || output.Contains("[33m")).ShouldBeTrue();
    }

    [Proves(typeof(TerminalSink), nameof(TerminalSink.OnRunCompletedAsync))]
    public static async Task VariousDurations_Should_FormatCorrectly()
    {
      using TimeWarp.Terminal.TestTerminal testTerminal = new();
      using TerminalSink terminalSink = new(testTerminal);

      List<TestNodeInfo> results =
      [
        new("NS.Class.QuickTest", "QuickTest", TestNodeState.Passed, TimeSpan.FromMilliseconds(5)),
        new("NS.Class.SlowTest", "SlowTest", TestNodeState.Passed, TimeSpan.FromSeconds(2.5))
      ];

      TestRunStats testRunStats = new(
        "DurationTest",
        DateTimeOffset.Now,
        TimeSpan.FromSeconds(2.505),
        PassedCount: 2,
        FailedCount: 0,
        SkippedCount: 0
      );

      await terminalSink.OnRunCompletedAsync(testRunStats, results);

      string output = testTerminal.Output;

      (output.Contains("0.01s") || output.Contains("0.00s")).ShouldBeTrue();
      output.ShouldContain("2.50s");
    }

    [Proves(typeof(TerminalSink), nameof(TerminalSink.OnRunCompletedAsync))]
    public static async Task EmptyResults_Should_RenderTableStructure()
    {
      using TimeWarp.Terminal.TestTerminal testTerminal = new();
      using TerminalSink terminalSink = new(testTerminal);

      TestRunStats testRunStats = new(
        "EmptyTest",
        DateTimeOffset.Now,
        TimeSpan.Zero,
        PassedCount: 0,
        FailedCount: 0,
        SkippedCount: 0
      );

      await terminalSink.OnRunCompletedAsync(testRunStats, []);

      string output = testTerminal.Output;

      output.ShouldContain("Test");
      output.ShouldContain("Status");

      output.ShouldContain("Total:");
      output.ShouldContain("0");
    }

    [Proves(typeof(TerminalSink), nameof(TerminalSink.OnRunCompletedAsync))]
    public static async Task NarrowWidth_Should_ClampInsteadOfThrowing()
    {
      using TimeWarp.Terminal.TestTerminal currentTestTerminal = new();
      using TerminalSink currentTerminalSink = new(currentTestTerminal, maxMessageWidth: 2);

      List<TestNodeInfo> results =
      [
        new("NS.Class.Narrow", "Narrow", TestNodeState.Failed, TimeSpan.FromMilliseconds(10), Message: "abcdef")
      ];

      TestRunStats testRunStats = new(
        "Narrow",
        DateTimeOffset.Now,
        TimeSpan.FromMilliseconds(10),
        PassedCount: 0,
        FailedCount: 1,
        SkippedCount: 0);

      await currentTerminalSink.OnRunCompletedAsync(testRunStats, results);

      string output = currentTestTerminal.Output;
      output.ShouldContain("...");
      output.ShouldNotContain("abcdef");

      using TimeWarp.Terminal.TestTerminal zeroTerminalTestTerminal = new();
      using TerminalSink zeroSinkTerminalSink = new(zeroTerminalTestTerminal, maxMessageWidth: 0);
      await zeroSinkTerminalSink.OnRunCompletedAsync(testRunStats, results);
      zeroTerminalTestTerminal.Output.ShouldContain("...");
    }

    [Proves(typeof(TerminalSink), nameof(TerminalSink.OnRunStartedAsync))]
    public static async Task InjectedTerminal_Should_RemainUsableAfterDispose()
    {
      using TimeWarp.Terminal.TestTerminal testTerminal = new();
      TerminalSink terminalSink = new(testTerminal);
      await terminalSink.OnRunStartedAsync("OwnedElsewhere");
      terminalSink.Dispose();

      string output = testTerminal.Output;
      output.ShouldContain("OwnedElsewhere");
    }
  }
}
