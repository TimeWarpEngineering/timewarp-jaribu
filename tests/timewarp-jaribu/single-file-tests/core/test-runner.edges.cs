#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Tests edge cases including generic methods, mismatched parameter counts,
// multi-tag no-match, non-qualifying methods, ValueTask, timeout, and cancellation.
#endregion

#region Design
// Naming convention: SUT_Action_Given_Should_Result
// - Namespace = SUT (TestRunner_)
// - Class = Action + Given (Edges_Given_)
// - Method = Given condition + Should + Result
// Full test name: TestRunner_.Edges_Given_.Discovery_Should_OmitNonQualifyingMethods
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

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Discovery_Should_OmitNonQualifyingMethods()
    {
      List<string> names =
      [
        .. TestRunner.DiscoverTests(typeof(EdgesDiscoveryFixture)).Select(methodInfo => methodInfo.Name)
      ];

      names.ShouldContain(nameof(EdgesDiscoveryFixture.ClosedMethod_Should_Run));
      names.ShouldNotContain(nameof(EdgesDiscoveryFixture.OpenMethod_Should_NotBeDiscovered));
      names.ShouldNotContain(nameof(EdgesDiscoveryFixture.NonQualifyingMethod_Should_BeSkipped));
      names.ShouldNotContain(nameof(EdgesDiscoveryFixture.ValueTask_Should_NotRunUntilSupported));
      names.Count.ShouldBe(1);

      EdgesCollectingSink edgesCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<EdgesDiscoveryFixture>(edgesCollectingSink);
      testRunStats.Success.ShouldBeTrue();
      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.TotalTests.ShouldBe(1);
      testRunStats.SignatureWarnings.Any(warning =>
        warning.Contains(nameof(EdgesDiscoveryFixture.ValueTask_Should_NotRunUntilSupported), StringComparison.Ordinal))
        .ShouldBeTrue();
      testRunStats.SignatureWarnings.Any(warning =>
        warning.Contains(nameof(EdgesDiscoveryFixture.OpenMethod_Should_NotBeDiscovered), StringComparison.Ordinal))
        .ShouldBeTrue();
      testRunStats.SignatureWarnings.Any(warning =>
        warning.Contains(nameof(EdgesDiscoveryFixture.NonQualifyingMethod_Should_BeSkipped), StringComparison.Ordinal))
        .ShouldBeFalse();
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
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

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task MultiTagNoMatch_Should_SkipWhenUnmatched()
    {
      EdgesTagFixture.Runs = 0;
      EdgesCollectingSink edgesCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<EdgesTagFixture>(edgesCollectingSink, filterTag: "unrelated");

      testRunStats.Success.ShouldBeTrue();
      testRunStats.SkippedCount.ShouldBe(1);
      testRunStats.PassedCount.ShouldBe(0);
      EdgesTagFixture.Runs.ShouldBe(0);
      edgesCollectingSink.Results.Single().State.ShouldBe(TestNodeState.Skipped);
      edgesCollectingSink.Results.Single().Message.ShouldBe("No matching tag 'unrelated'");
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task MultiTag_Should_RunWhenAnyTagMatches()
    {
      EdgesTagFixture.Runs = 0;
      EdgesCollectingSink edgesCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<EdgesTagFixture>(edgesCollectingSink, filterTag: "no-match2");

      testRunStats.Success.ShouldBeTrue();
      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.SkippedCount.ShouldBe(0);
      EdgesTagFixture.Runs.ShouldBe(1);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task HangingTest_Should_Timeout()
    {
      EdgesCollectingSink edgesCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<EdgesTimeoutFixture>(edgesCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBe(1);
      TestNodeInfo testNodeInfo = edgesCollectingSink.Results.Single();
      testNodeInfo.State.ShouldBe(TestNodeState.Timeout);
      testNodeInfo.Exception.ShouldNotBeNull();
      testNodeInfo.Exception.ShouldBeOfType<TimeoutException>();
      testNodeInfo.Message.ShouldNotBeNull();
      testNodeInfo.Message.ShouldContain("Timeout");
      testNodeInfo.Duration.ShouldNotBeNull();
      testNodeInfo.Duration.Value.ShouldBeLessThan(TimeSpan.FromSeconds(1.5));
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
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

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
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

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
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

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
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

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task EmptyClass_Should_FailUnlessAllowEmpty()
    {
      EdgesEmptyFixture.CleanUpCount = 0;
      List<string> names =
      [
        .. TestRunner.DiscoverTests(typeof(EdgesEmptyFixture)).Select(methodInfo => methodInfo.Name)
      ];
      names.ShouldBeEmpty();

      EdgesCollectingSink currentEdgesCollectingSink = new();
      TestRunStats currentTestRunStats = await TestRunner.RunTestsAsync<EdgesEmptyFixture>(currentEdgesCollectingSink);

      currentTestRunStats.Success.ShouldBeFalse();
      currentTestRunStats.FailedCount.ShouldBe(1);
      currentTestRunStats.PassedCount.ShouldBe(0);
      currentEdgesCollectingSink.Results.Single().DisplayName.ShouldBe("NoTests");
      currentTestRunStats.SignatureWarnings.Any(warning =>
        warning.Contains(nameof(EdgesEmptyFixture.ValueTask_Should_NotRunUntilSupported), StringComparison.Ordinal))
        .ShouldBeTrue();
      EdgesEmptyFixture.CleanUpCount.ShouldBe(0);

      EdgesCollectingSink allowEdgesCollectingSink = new();
      TestRunStats allowedStatsTestRunStats = await TestRunner.RunTestsAsync<EdgesEmptyFixture>(allowEdgesCollectingSink, allowEmpty: true);
      allowedStatsTestRunStats.Success.ShouldBeTrue();
      allowedStatsTestRunStats.TotalTests.ShouldBe(0);
      allowEdgesCollectingSink.Results.ShouldBeEmpty();
      EdgesEmptyFixture.CleanUpCount.ShouldBe(0);
    }
  }

  public class EdgesDiscoveryFixture
  {
    public static async Task ClosedMethod_Should_Run()
    {
      await Task.CompletedTask;
    }

    public static async Task OpenMethod_Should_NotBeDiscovered<T>()
    {
      await Task.CompletedTask;
    }

    public static void NonQualifyingMethod_Should_BeSkipped()
    {
    }

    private static async Task PrivateMethod_Should_BeSkipped()
    {
      await Task.CompletedTask;
    }

    public static ValueTask ValueTask_Should_NotRunUntilSupported()
    {
      return ValueTask.CompletedTask;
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
    public static async Task MultiTagNoMatch_Should_SkipWhenUnmatched()
    {
      Runs++;
      await Task.CompletedTask;
    }
  }

  public class EdgesTimeoutFixture
  {
    [Timeout(100)]
    public static async Task HangingTest_Should_Timeout()
    {
      await Task.Delay(TimeSpan.FromSeconds(2));
    }
  }

  public class EdgesCancellationFixture
  {
    public static async Task CancellationToken_Should_BeSupported(CancellationToken cancellationToken = default)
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

  public class EdgesEmptyFixture
  {
    public static int CleanUpCount;

    public static async Task CleanUp()
    {
      CleanUpCount++;
      await Task.CompletedTask;
    }

    public static void NonQualifyingMethod_Should_BeSkipped()
    {
    }

    private static async Task PrivateMethod_Should_BeSkipped()
    {
      await Task.CompletedTask;
    }

    public static ValueTask ValueTask_Should_NotRunUntilSupported()
    {
      return ValueTask.CompletedTask;
    }
  }
}
