#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Locks [Input] node identity: distinct stable uids, and discovery counts that match the run.
#endregion

#region Design
// Fixtures are not registered. The meta-tests drive them through DiscoverTestCases and RunTestsAsync
// so a failing row is an expected result, not a suite failure.
// A bad once-hook is an Error on the same nodes discovery lists, including one node
// for a skipped or tag-mismatched method that also has [Input] rows.

// Awaited async exceptions are Failed. FailedCount includes them.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  [TestTag("Jaribu")]
  public class InputIdentity_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<InputIdentity_Given_>();

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task SeveralShapes_Should_MatchDiscoveryToRun()
    {
      List<string> discovered = [.. TestRunner.DiscoverTestCases(typeof(ShapeFixture)).Select(reportedTestCase => reportedTestCase.Uid)];
      List<string> again = [.. TestRunner.DiscoverTestCases(typeof(ShapeFixture)).Select(reportedTestCase => reportedTestCase.Uid)];
      again.ShouldBe(discovered);

      CollectingSink collectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<ShapeFixture>(collectingSink);
      List<string> ran = [.. collectingSink.Results.Select(testNodeInfo => testNodeInfo.Uid)];

      ran.ShouldBe(discovered);
      testRunStats.TotalTests.ShouldBe(discovered.Count);
      testRunStats.FailedCount.ShouldBe(1);
      testRunStats.PassedCount.ShouldBe(4);
      testRunStats.SkippedCount.ShouldBe(1);

      string prefix = $"{typeof(ShapeFixture).FullName}.";
      discovered.ShouldContain($"{prefix}Plain");
      discovered.ShouldNotContain($"{prefix}Plain[0]");
      discovered.ShouldContain($"{prefix}Duplicates[0]");
      discovered.ShouldContain($"{prefix}Duplicates[1]");
      discovered.ShouldContain($"{prefix}Skipped");
      discovered.ShouldNotContain($"{prefix}Skipped[0]");
      discovered.ShouldContain($"{prefix}FailThenPass[0]");
      discovered.ShouldContain($"{prefix}FailThenPass[1]");

      TestNodeInfo firstTestNodeInfo = collectingSink.Results.Single(testNodeInfo => testNodeInfo.Uid.EndsWith("FailThenPass[0]", StringComparison.Ordinal));
      TestNodeInfo secondTestNodeInfo = collectingSink.Results.Single(testNodeInfo => testNodeInfo.Uid.EndsWith("FailThenPass[1]", StringComparison.Ordinal));
      firstTestNodeInfo.State.ShouldBe(TestNodeState.Failed);
      secondTestNodeInfo.State.ShouldBe(TestNodeState.Passed);
      firstTestNodeInfo.Uid.ShouldNotBe(secondTestNodeInfo.Uid);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task SelectedOrdinal_Should_RunOnlyThatRow()
    {
      CollectingSink collectingSink = new();
      string failingUid = $"{typeof(FailThenPassFixture).FullName}.Case[0]";
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<FailThenPassFixture>(
        collectingSink,
        new TestRunOptions { CasePredicate = reportedTestCase => reportedTestCase.Uid == failingUid });

      testRunStats.TotalTests.ShouldBe(1);
      testRunStats.FailedCount.ShouldBe(1);
      testRunStats.PassedCount.ShouldBe(0);
      collectingSink.Results.Single().Uid.ShouldBe(failingUid);
      collectingSink.Results.Single().State.ShouldBe(TestNodeState.Failed);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task BadSetupOnce_Should_FailEachInputRow()
    {
      CollectingSink collectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<BadSetupOnceFixture>(collectingSink);

      testRunStats.FailedCount.ShouldBe(2);
      testRunStats.PassedCount.ShouldBe(0);
      collectingSink.Results.Count.ShouldBe(2);
      collectingSink.Results[0].Uid.ShouldBe($"{typeof(BadSetupOnceFixture).FullName}.Case[0]");
      collectingSink.Results[1].Uid.ShouldBe($"{typeof(BadSetupOnceFixture).FullName}.Case[1]");
      collectingSink.Results[0].State.ShouldBe(TestNodeState.Error);
      collectingSink.Results[1].State.ShouldBe(TestNodeState.Error);
      collectingSink.Results[0].Uid.ShouldNotBe(collectingSink.Results[1].Uid);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task BadHook_Should_MatchDiscoveryForSkippedAndTaggedInputs()
    {
      const string filterTag = "Wanted";
      Type type = typeof(BadHookSkippedInputsFixture);
      List<string> discovered =
      [
        .. TestRunner.DiscoverTestCases(type, new TestRunOptions { IncludeTags = [filterTag] }).Select(reportedTestCase => reportedTestCase.Uid)
      ];

      CollectingSink currentCollectingSink = new();
      TestRunStats currentTestRunStats = await TestRunner.RunTestsAsync(type, currentCollectingSink, new TestRunOptions { IncludeTags = [filterTag] });
      List<string> ran = [.. currentCollectingSink.Results.Select(testNodeInfo => testNodeInfo.Uid)];

      ran.ShouldBe(discovered);
      currentTestRunStats.FailedCount.ShouldBe(discovered.Count);
      currentTestRunStats.PassedCount.ShouldBe(0);
      currentTestRunStats.SkippedCount.ShouldBe(0);

      string prefix = $"{type.FullName}.";
      string skippedUid = $"{prefix}Skipped";
      string taggedUid = $"{prefix}Tagged";
      discovered.ShouldBe(
      [
        skippedUid,
        taggedUid,
        $"{prefix}Live[0]",
        $"{prefix}Live[1]"
      ]);
      currentCollectingSink.Results.Single(testNodeInfo => testNodeInfo.Uid == skippedUid).State.ShouldBe(TestNodeState.Error);
      currentCollectingSink.Results.Single(testNodeInfo => testNodeInfo.Uid == taggedUid).State.ShouldBe(TestNodeState.Error);

      CollectingSink selectedCollectingSink = new();
      TestRunStats selectedStatsTestRunStats = await TestRunner.RunTestsAsync(
        type,
        selectedCollectingSink,
        new TestRunOptions { IncludeTags = [filterTag], CasePredicate = reportedTestCase => reportedTestCase.Uid == skippedUid });
      selectedStatsTestRunStats.TotalTests.ShouldBe(1);
      selectedStatsTestRunStats.FailedCount.ShouldBe(1);
      selectedCollectingSink.Results.Single().Uid.ShouldBe(skippedUid);

      CollectingSink expandedCollectingSink = new();
      TestRunStats expandedStatsTestRunStats = await TestRunner.RunTestsAsync(
        type,
        expandedCollectingSink,
        new TestRunOptions { IncludeTags = [filterTag], CasePredicate = reportedTestCase => reportedTestCase.Uid == $"{skippedUid}[0]" });
      expandedStatsTestRunStats.TotalTests.ShouldBe(0);
      expandedCollectingSink.Results.ShouldBeEmpty();
    }

    private sealed class CollectingSink : ITestResultSink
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

    private sealed class ShapeFixture
    {
      public static async Task Plain()
      {
        await Task.CompletedTask;
      }

      [Input("same")]
      [Input("same")]
      public static async Task Duplicates(string value)
      {
        _ = value;
        await Task.CompletedTask;
      }

      [Skip("row stays one node")]
      [Input("a")]
      [Input("b")]
      public static async Task Skipped(string value)
      {
        _ = value;
        await Task.CompletedTask;
      }

      [Input("fail")]
      [Input("pass")]
      public static async Task FailThenPass(string value)
      {
        if (value == "fail")
        {
          throw new InvalidOperationException("first input fails");
        }

        await Task.CompletedTask;
      }
    }

    private sealed class FailThenPassFixture
    {
      [Input("fail")]
      [Input("pass")]
      public static async Task Case(string value)
      {
        if (value == "fail")
        {
          throw new InvalidOperationException("first input fails");
        }

        await Task.CompletedTask;
      }
    }

    private sealed class BadSetupOnceFixture
    {
      public static Task SetupOnce(int unused)
      {
        _ = unused;
        return Task.CompletedTask;
      }

      [Input(1)]
      [Input(2)]
      public static async Task Case(int value)
      {
        _ = value;
        await Task.CompletedTask;
      }
    }

    private sealed class BadHookSkippedInputsFixture
    {
      public static Task SetupOnce(int unused)
      {
        _ = unused;
        return Task.CompletedTask;
      }

      [Skip("one node")]
      [Input("a")]
      [Input("b")]
      public static async Task Skipped(string value)
      {
        _ = value;
        await Task.CompletedTask;
      }

      [TestTag("Other")]
      [Input("a")]
      [Input("b")]
      public static async Task Tagged(string value)
      {
        _ = value;
        await Task.CompletedTask;
      }

      [Input(1)]
      [Input(2)]
      public static async Task Live(int value)
      {
        _ = value;
        await Task.CompletedTask;
      }
    }
  }
}
