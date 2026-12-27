#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Covers TestHelpers, NullSink, RunTests<T> exit codes, and [Input(null)].
#endregion

#region Design
// Fixtures are nested and unregistered, so a failing row is an expected result.
// RunTests writes through TerminalSink. These tests redirect Terminal.Out so that
// output does not look like a suite failure. Exit codes follow ExitCodeFor:
// 0 when the run succeeded, 1 when a node failed, the class was empty, or the token fired.
// [Input(null)] is one row whose argument is null and whose display name ends in (null).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  [TestTag("Jaribu")]
  public class ExitAndHelpers_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<ExitAndHelpers_Given_>();

    [Proves(typeof(TestHelpers), nameof(TestHelpers.FormatTestName))]
    public static async Task FormatTestName_Should_TouchTheMethodNameOnly()
    {
      TestHelpers.FormatTestName("CatchAllInOptionShouldFail")
        .ShouldBe("Catch All In Option Should Fail");
      TestHelpers.FormatTestName("Simple").ShouldBe("Simple");
      TestHelpers.FormatTestName("Method(Foo, Bar)").ShouldBe("Method(Foo, Bar)");
      TestHelpers.FormatTestName("AddsNumbers(Foo, Bar)").ShouldBe("Adds Numbers(Foo, Bar)");

      using TestTerminal testTerminal = new();
      using TerminalSink terminalSink = new(testTerminal);
      await terminalSink.OnTestStartedAsync(new TestNodeInfo(
        "uid",
        "AddsNumbers(Foo, Bar)",
        TestNodeState.InProgress));
      testTerminal.Output.ShouldContain("Adds Numbers(Foo, Bar)");
      testTerminal.Output.ShouldNotContain("Adds Numbers( Foo");
    }

    [Proves(typeof(TestHelpers), nameof(TestHelpers.TestPassed))]
    public static async Task StatusLines_Should_NameTheOutcome()
    {
      using TestTerminal testTerminal = new();
      TestHelpers.TestPassed(testTerminal);
      TestHelpers.TestFailed(testTerminal, "boom");

      string text = testTerminal.Output;
      text.ShouldContain("PASSED");
      text.ShouldContain("FAILED: boom");
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task NullSink_Should_DiscardEventsAndKeepStats()
    {
      NullSink.Instance.ShouldBeSameAs(NullSink.Instance);
      TestNodeInfo testNodeInfo = new("uid", "Name", TestNodeState.Passed);
      Task discovered = NullSink.Instance.OnTestDiscoveredAsync(testNodeInfo);
      Task started = NullSink.Instance.OnTestStartedAsync(testNodeInfo);
      Task completed = NullSink.Instance.OnTestCompletedAsync(testNodeInfo);
      Task runStarted = NullSink.Instance.OnRunStartedAsync("Class", "tag");
      TestRunStats emptyTestRunStats = new("Class", DateTimeOffset.UtcNow, TimeSpan.Zero, 0, 0, 0);
      Task runCompleted = NullSink.Instance.OnRunCompletedAsync(emptyTestRunStats, []);
      discovered.IsCompletedSuccessfully.ShouldBeTrue();
      started.IsCompletedSuccessfully.ShouldBeTrue();
      completed.IsCompletedSuccessfully.ShouldBeTrue();
      runStarted.IsCompletedSuccessfully.ShouldBeTrue();
      runCompleted.IsCompletedSuccessfully.ShouldBeTrue();

      TestRunStats passedTestRunStats = await TestRunner.RunTestsAsync<PassingExitFixture>(NullSink.Instance);
      passedTestRunStats.Success.ShouldBeTrue();
      passedTestRunStats.PassedCount.ShouldBe(1);

      TestRunStats failedTestRunStats = await TestRunner.RunTestsAsync<FailingExitFixture>(NullSink.Instance);
      failedTestRunStats.Success.ShouldBeFalse();
      failedTestRunStats.FailedCount.ShouldBe(1);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTests))]
    public static async Task RunTests_Should_MapOutcomesToExitCodes()
    {
      (await RunQuietAsync(() => TestRunner.RunTests<PassingExitFixture>())).ShouldBe(0);
      (await RunQuietAsync(() => TestRunner.RunTests<SkippedExitFixture>())).ShouldBe(0);
      (await RunQuietAsync(() => TestRunner.RunTests<FailingExitFixture>())).ShouldBe(1);
      (await RunQuietAsync(() => TestRunner.RunTests<TimeoutExitFixture>())).ShouldBe(1);
      (await RunQuietAsync(() => TestRunner.RunTests<EmptyExitFixture>())).ShouldBe(1);
      (await RunQuietAsync(() => TestRunner.RunTests<EmptyExitFixture>(allowEmpty: true))).ShouldBe(0);

      using CancellationTokenSource cancellationTokenSource = new();
      cancellationTokenSource.Cancel();
      int cancelled = await RunQuietAsync(
        () => TestRunner.RunTests<PassingExitFixture>(cancellationToken: cancellationTokenSource.Token));
      cancelled.ShouldBe(1);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task InputNull_Should_RunOneRowWhoseArgumentIsNull()
    {
      NullInputFixture.Seen = "unset";
      List<ReportedTestCase> discovered = [.. TestRunner.DiscoverTestCases(typeof(NullInputFixture))];
      discovered.Count.ShouldBe(1);
      discovered[0].Uid.ShouldBe($"{typeof(NullInputFixture).FullName}.One[0]");
      discovered[0].DisplayName.ShouldBe("One(null)");
      IReadOnlyList<object?>? parameters = discovered[0].Parameters;
      parameters.ShouldNotBeNull();
      parameters.Count.ShouldBe(1);
      parameters[0].ShouldBeNull();

      ExitCollectingSink exitCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<NullInputFixture>(exitCollectingSink);
      testRunStats.Success.ShouldBeTrue();
      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.FailedCount.ShouldBe(0);
      exitCollectingSink.Results.Single().State.ShouldBe(TestNodeState.Passed);
      exitCollectingSink.Results.Single().DisplayName.ShouldBe("One(null)");
      NullInputFixture.Seen.ShouldBeNull();
    }

    private static async Task<int> RunQuietAsync(Func<Task<int>> run)
    {
      TextWriter textWriter = Terminal.Out;
      Terminal.SetOut(TextWriter.Null);
      try
      {
        return await run().ConfigureAwait(false);
      }
      finally
      {
        Terminal.SetOut(textWriter);
      }
    }

    private sealed class ExitCollectingSink : ITestResultSink
    {
      public List<TestNodeInfo> Results { get; } = [];

      public Task OnTestDiscoveredAsync(TestNodeInfo node) => Task.CompletedTask;

      public Task OnTestStartedAsync(TestNodeInfo node) => Task.CompletedTask;

      public Task OnTestCompletedAsync(TestNodeInfo node)
      {
        Results.Add(node);
        return Task.CompletedTask;
      }

      public Task OnRunStartedAsync(string className, string? filterTag = null) => Task.CompletedTask;

      public Task OnRunCompletedAsync(TestRunStats stats, IReadOnlyList<TestNodeInfo> results) =>
        Task.CompletedTask;
    }

    private sealed class PassingExitFixture
    {
      public static Task One() => Task.CompletedTask;
    }

    private sealed class FailingExitFixture
    {
      public static Task One() => throw new InvalidOperationException("exit boom");
    }

    private sealed class SkippedExitFixture
    {
      [Skip("not this one")]
      public static Task One() => Task.CompletedTask;
    }

    private sealed class TimeoutExitFixture
    {
      [Timeout(20)]
      public static async Task One()
      {
        await Task.Delay(5000).ConfigureAwait(false);
      }
    }

    private sealed class EmptyExitFixture
    {
    }

    private sealed class NullInputFixture
    {
      public static string? Seen;

      [Input(null)]
      public static Task One(string? value)
      {
        Seen = value;
        return Task.CompletedTask;
      }
    }
  }
}
