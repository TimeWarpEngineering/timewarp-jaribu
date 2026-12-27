#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Tests parameter mismatches, multiple tags, timeouts, cancellation, and setup failures.
#endregion

#region Design
// Naming convention: SUT_Action_Given_Should_Result
// - Namespace = SUT (TestRunner_)
// - Class = Action + Given (Edges_Given_)
// - Method = Given condition + Should + Result
// Full test name: TestRunner_.Edges_Given_.HangingTest_Should_Timeout
//
// Fixtures are not ModuleInitializer-registered. The timeout fixture uses 100ms so the
// meta-test proves Timeout without hanging the suite. A CancellationToken parameter is
// discovered and then fails Invoke, because Invoke does not fill optional arguments.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  using System.Reflection;
  sealed class EdgesCollectingSink : ITestResultSink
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
    public Task OnRunCompletedAsync(TestRunStats stats, IReadOnlyList<TestNodeInfo> results) => Task.CompletedTask;
  }

  [TestTag("Jaribu")]
  public class Edges_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Edges_Given_>();

    public static async Task MismatchedParamCount_Should_FailWithoutRunningBody()
    {
      EdgesMismatchFixture.BodyRuns = 0;
      EdgesCollectingSink edgesCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<EdgesMismatchFixture>(edgesCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBe(1);
      testRunStats.PassedCount.ShouldBe(0);
      EdgesMismatchFixture.BodyRuns.ShouldBe(0);

      TestNodeInfo testNodeInfo = edgesCollectingSink.Results.Single();
      testNodeInfo.State.ShouldBe(TestNodeState.Error);
      testNodeInfo.Exception.ShouldNotBeNull();
      testNodeInfo.Exception.ShouldBeOfType<TargetParameterCountException>();
    }

    public static async Task MultiTagNoMatch_Should_OmitWhenUnmatched()
    {
      EdgesTagFixture.Runs = 0;
      EdgesCollectingSink edgesCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<EdgesTagFixture>(edgesCollectingSink, new TestRunOptions { IncludeTags = ["unrelated"] });

      testRunStats.Success.ShouldBeTrue();
      testRunStats.FilteredCount.ShouldBe(1);
      testRunStats.PassedCount.ShouldBe(0);
      EdgesTagFixture.Runs.ShouldBe(0);
      edgesCollectingSink.Results.ShouldBeEmpty();
    }

    public static async Task MultiTag_Should_RunWhenAnyTagMatches()
    {
      EdgesTagFixture.Runs = 0;
      EdgesCollectingSink edgesCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<EdgesTagFixture>(edgesCollectingSink, new TestRunOptions { IncludeTags = ["no-match2"] });

      testRunStats.Success.ShouldBeTrue();
      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.SkippedCount.ShouldBe(0);
      EdgesTagFixture.Runs.ShouldBe(1);
    }

    public static async Task HangingTest_Should_Timeout()
    {
      EdgesCollectingSink edgesCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<EdgesTimeoutFixture>(edgesCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBe(1);
      TestNodeInfo testNodeInfo = edgesCollectingSink.Results.Single();
      testNodeInfo.State.ShouldBe(TestNodeState.Timeout);
      EdgesTimeoutFixture.BodyCancellationToken.IsCancellationRequested.ShouldBeTrue();
      testNodeInfo.Exception.ShouldNotBeNull();
      testNodeInfo.Exception.ShouldBeOfType<TimeoutException>();
      testNodeInfo.Message.ShouldNotBeNull();
      testNodeInfo.Message.ShouldContain("Timeout");
      testNodeInfo.Duration.ShouldNotBeNull();
      testNodeInfo.Duration.Value.ShouldBeLessThan(TimeSpan.FromSeconds(1.5));
    }

    public static async Task TimedBody_Should_ObserveRunCancellation()
    {
      using CancellationTokenSource cancellationTokenSource = new();
      CancellationToken outerCancellationToken = TestRunner.AmbientCancellationToken;
      EdgesCollectingSink edgesCollectingSink = new();
      EdgesRunCancellationFixture.CancellationTokenSource = cancellationTokenSource;
      await TestRunner.RunTestsAsync<EdgesRunCancellationFixture>(
        edgesCollectingSink, cancellationToken: cancellationTokenSource.Token);

      edgesCollectingSink.Results.Single().State.ShouldBe(TestNodeState.Cancelled);
      EdgesRunCancellationFixture.BodyCancellationToken.IsCancellationRequested.ShouldBeTrue();
      TestRunner.AmbientCancellationToken.ShouldBe(outerCancellationToken);
    }

    public static async Task CancellationToken_Should_FailParameterCount()
    {
      EdgesCollectingSink edgesCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<EdgesCancellationFixture>(edgesCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBe(1);
      TestNodeInfo testNodeInfo = edgesCollectingSink.Results.Single();
      testNodeInfo.State.ShouldBe(TestNodeState.Error);
      testNodeInfo.Exception.ShouldNotBeNull();
      testNodeInfo.Exception.ShouldBeOfType<TargetParameterCountException>();
    }

    public static async Task AmbiguousSetup_Should_BeError()
    {
      EdgesAmbiguousSetupFixture.BodyRuns = 0;
      EdgesCollectingSink edgesCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<EdgesAmbiguousSetupFixture>(edgesCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBe(1);
      EdgesAmbiguousSetupFixture.BodyRuns.ShouldBe(0);
      TestNodeInfo testNodeInfo = edgesCollectingSink.Results.Single();
      testNodeInfo.State.ShouldBe(TestNodeState.Error);
      testNodeInfo.Exception.ShouldBeOfType<InvalidOperationException>();
      testNodeInfo.Exception!.Message.ShouldContain("multiple methods named");
      testNodeInfo.Exception.Message.ShouldContain(typeof(EdgesAmbiguousSetupFixture).FullName!);
    }

    public static async Task ParameterisedSetup_Should_BeError()
    {
      EdgesSetupParameterFixture.BodyRuns = 0;
      EdgesCollectingSink edgesCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<EdgesSetupParameterFixture>(edgesCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBe(1);
      EdgesSetupParameterFixture.BodyRuns.ShouldBe(0);
      TestNodeInfo testNodeInfo = edgesCollectingSink.Results.Single();
      testNodeInfo.State.ShouldBe(TestNodeState.Error);
      testNodeInfo.Exception.ShouldBeOfType<InvalidOperationException>();
      testNodeInfo.Exception!.Message.ShouldContain("public static Task");
      testNodeInfo.Exception.Message.ShouldContain(typeof(EdgesSetupParameterFixture).FullName!);
    }

    public static async Task SetupThrow_Should_StayFailed()
    {
      EdgesCollectingSink edgesCollectingSink = new();
      TestRunStats syncStatsTestRunStats = await TestRunner.RunTestsAsync<EdgesSetupThrowFixture>(edgesCollectingSink);
      TestRunStats asyncStatsTestRunStats = await TestRunner.RunTestsAsync<EdgesSetupAsyncThrowFixture>(edgesCollectingSink);

      syncStatsTestRunStats.Success.ShouldBeFalse();
      asyncStatsTestRunStats.Success.ShouldBeFalse();
      TestNodeInfo syncNodeTestNodeInfo = edgesCollectingSink.Results.Single(testNodeInfo => testNodeInfo.DisplayName == "Sync");
      syncNodeTestNodeInfo.State.ShouldBe(TestNodeState.Failed);
      syncNodeTestNodeInfo.Exception.ShouldBeOfType<InvalidOperationException>();
      syncNodeTestNodeInfo.Exception.Message.ShouldBe("setup boom");

      TestNodeInfo asyncNodeTestNodeInfo = edgesCollectingSink.Results.Single(testNodeInfo => testNodeInfo.DisplayName == "Async");
      asyncNodeTestNodeInfo.State.ShouldBe(TestNodeState.Failed);
      asyncNodeTestNodeInfo.Exception.ShouldBeOfType<InvalidOperationException>();
      asyncNodeTestNodeInfo.Exception.Message.ShouldBe("setup async");
    }
  }

  public class EdgesMismatchFixture
  {
    public static int BodyRuns;

    [Input]
    public static async Task MismatchedParamCount_Should_FailGracefully(string p1, int p2, bool p3)
    {
      BodyRuns++;
      _ = p1;
      _ = p2;
      _ = p3;
      await Task.CompletedTask;
    }
  }

  public class EdgesTagFixture
  {
    public static int Runs;

    [TestTag("no-match1")]
    [TestTag("no-match2")]
    public static async Task MultiTagNoMatch_Should_OmitWhenUnmatched()
    {
      Runs++;
      await Task.CompletedTask;
    }
  }

  public class EdgesTimeoutFixture
  {
    public static CancellationToken BodyCancellationToken;

    [Timeout(100)]
    public static async Task HangingTest_Should_Timeout()
    {
      BodyCancellationToken = TestRunner.AmbientCancellationToken;
      await Task.Delay(TimeSpan.FromSeconds(2), BodyCancellationToken);
    }
  }

  public class EdgesRunCancellationFixture
  {
    public static CancellationTokenSource CancellationTokenSource = null!;
    public static CancellationToken BodyCancellationToken;

    [Timeout(5000)]
    public static async Task CancelRun()
    {
      await Task.Yield();
      BodyCancellationToken = TestRunner.AmbientCancellationToken;
      CancellationTokenSource.Cancel();
    }
  }

  public class EdgesCancellationFixture
  {
    public static async Task CancellationTokenParameter_Should_FailParameterCount(CancellationToken cancellationToken = default)
    {
      cancellationToken.ThrowIfCancellationRequested();
      await Task.CompletedTask;
    }
  }

  public class EdgesAmbiguousSetupFixture
  {
    public static int BodyRuns;

    public static Task Setup() => Task.CompletedTask;

    public static Task Setup(int value)
    {
      _ = value;
      return Task.CompletedTask;
    }

    public static async Task Only()
    {
      BodyRuns++;
      await Task.CompletedTask;
    }
  }

  public class EdgesSetupParameterFixture
  {
    public static int BodyRuns;

    public static Task Setup(int value)
    {
      _ = value;
      return Task.CompletedTask;
    }

    public static async Task Only()
    {
      BodyRuns++;
      await Task.CompletedTask;
    }
  }

  public class EdgesSetupThrowFixture
  {
    public static Task Setup() => throw new InvalidOperationException("setup boom");

    public static async Task Sync() => await Task.CompletedTask;
  }

  public class EdgesSetupAsyncThrowFixture
  {
    public static async Task Setup()
    {
      await Task.Yield();
      throw new InvalidOperationException("setup async");
    }

    public static async Task Async() => await Task.CompletedTask;
  }
}
