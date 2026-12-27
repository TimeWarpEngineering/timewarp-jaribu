#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Tests for test runner reporting output and cleanup lifecycle hooks
#endregion

#region Design
// Naming convention: SUT_Action_Given_Should_Result
// - Namespace = SUT (TestRunner_)
// - Class = Action + Given (Reporting_Given_)
// - Method = Given condition + Should + Result
// Full test name: TestRunner_.Reporting_Given_.MixedResults_Should_CountPassesAndFailure
//
// Fixtures are not registered. Reporting_Given_ asserts stats and CleanUp counts.
// A class with no qualifying methods fails unless allowEmpty is set, and does not
// invoke CleanUp, because CleanUp runs from each executed test.
// Runner pass/fail counters are per RunTestsAsync call.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  sealed class ReportingCollectingSink : ITestResultSink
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

  [TestTag("Output")]
  public class Reporting_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Reporting_Given_>();

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task MixedResults_Should_CountPassesAndFailure()
    {
      ReportingMixedFixture.Reset();
      ReportingCollectingSink reportingCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<ReportingMixedFixture>(reportingCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.PassedCount.ShouldBe(2);
      testRunStats.FailedCount.ShouldBe(1);
      testRunStats.TotalTests.ShouldBe(3);
      testRunStats.ClassName.ShouldBe(nameof(ReportingMixedFixture));
      ReportingMixedFixture.CleanUpCount.ShouldBe(3);
      ReportingMixedFixture.PassCount.ShouldBe(2);

      TestNodeInfo testNodeInfo = reportingCollectingSink.Results.Single(testNodeInfo =>
        testNodeInfo.DisplayName == nameof(ReportingMixedFixture.MixedResults_Should_CountFailingTest));
      testNodeInfo.State.ShouldBe(TestNodeState.Failed);
      testNodeInfo.Exception.ShouldNotBeNull();
      testNodeInfo.Exception.ShouldBeOfType<InvalidOperationException>();
      testNodeInfo.Exception.Message.ShouldContain("REPORT-01");
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task MultipleRuns_Should_NotAccumulateCounters()
    {
      ReportingMixedFixture.Reset();
      ReportingCollectingSink firstSinkReportingCollectingSink = new();
      TestRunStats firstTestRunStats = await TestRunner.RunTestsAsync<ReportingMixedFixture>(firstSinkReportingCollectingSink);
      ReportingCollectingSink secondSinkReportingCollectingSink = new();
      TestRunStats secondTestRunStats = await TestRunner.RunTestsAsync<ReportingMixedFixture>(secondSinkReportingCollectingSink);

      firstTestRunStats.PassedCount.ShouldBe(2);
      firstTestRunStats.FailedCount.ShouldBe(1);
      secondTestRunStats.PassedCount.ShouldBe(2);
      secondTestRunStats.FailedCount.ShouldBe(1);
      ReportingMixedFixture.CleanUpCount.ShouldBe(6);
      ReportingMixedFixture.PassCount.ShouldBe(4);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task FilteredContext_Should_RunUntaggedAndSkipTagged()
    {
      ReportingFilterFixture.Reset();
      ReportingCollectingSink reportingCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<ReportingFilterFixture>(reportingCollectingSink, new TestRunOptions { IncludeTags = ["feature"] });

      testRunStats.Success.ShouldBeTrue();
      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.SkippedCount.ShouldBe(1);
      ReportingFilterFixture.UntaggedRuns.ShouldBe(1);
      ReportingFilterFixture.TaggedRuns.ShouldBe(0);

      TestNodeInfo testNodeInfo = reportingCollectingSink.Results.Single(testNodeInfo => testNodeInfo.State == TestNodeState.Skipped);
      testNodeInfo.DisplayName.ShouldBe(nameof(ReportingFilterFixture.TaggedMethod_Should_SkipWhenUnmatched));
      testNodeInfo.Message.ShouldBe("No matching tag 'feature'");
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task EmptyClass_Should_FailUnlessAllowEmpty()
    {
      ReportingEmptyClassFixture.CleanUpCount = 0;
      TestRunner.DiscoverTests(typeof(ReportingEmptyClassFixture)).ShouldBeEmpty();

      ReportingCollectingSink currentReportingCollectingSink = new();
      TestRunStats currentTestRunStats = await TestRunner.RunTestsAsync<ReportingEmptyClassFixture>(currentReportingCollectingSink);

      currentTestRunStats.Success.ShouldBeFalse();
      currentTestRunStats.FailedCount.ShouldBe(1);
      currentTestRunStats.PassedCount.ShouldBe(0);
      currentTestRunStats.ClassName.ShouldBe(nameof(ReportingEmptyClassFixture));
      currentReportingCollectingSink.Results.Single().DisplayName.ShouldBe("NoTests");
      currentTestRunStats.SignatureWarnings.Any(warning =>
        warning.Contains(nameof(ReportingEmptyClassFixture.ValueTask_Should_NotRunUntilSupported), StringComparison.Ordinal))
        .ShouldBeTrue();
      ReportingEmptyClassFixture.CleanUpCount.ShouldBe(0);

      ReportingCollectingSink allowedReportingCollectingSink = new();
      TestRunStats allowedStatsTestRunStats = await TestRunner.RunTestsAsync<ReportingEmptyClassFixture>(
        allowedReportingCollectingSink,
        new TestRunOptions { AllowEmpty = true });
      allowedStatsTestRunStats.Success.ShouldBeTrue();
      allowedStatsTestRunStats.TotalTests.ShouldBe(0);
      allowedReportingCollectingSink.Results.ShouldBeEmpty();
      ReportingEmptyClassFixture.CleanUpCount.ShouldBe(0);
    }
  }

  public class ReportingMixedFixture
  {
    public static int CleanUpCount;
    public static int PassCount;

    public static void Reset()
    {
      CleanUpCount = 0;
      PassCount = 0;
    }

    public static async Task CleanUp()
    {
      CleanUpCount++;
      await Task.CompletedTask;
    }

    public static async Task MixedResults_Should_CountPassingTest1()
    {
      PassCount++;
      await Task.CompletedTask;
    }

    public static async Task MixedResults_Should_CountPassingTest2()
    {
      PassCount++;
      await Task.CompletedTask;
    }

    public static async Task MixedResults_Should_CountFailingTest()
    {
      await Task.CompletedTask;
      throw new InvalidOperationException("Intentional fail for REPORT-01");
    }
  }

  public class ReportingFilterFixture
  {
    public static int UntaggedRuns;
    public static int TaggedRuns;

    public static void Reset()
    {
      UntaggedRuns = 0;
      TaggedRuns = 0;
    }

    public static async Task FilteredContext_Should_RunPassingTest()
    {
      UntaggedRuns++;
      await Task.CompletedTask;
    }

    [TestTag("other")]
    public static async Task TaggedMethod_Should_SkipWhenUnmatched()
    {
      TaggedRuns++;
      await Task.CompletedTask;
    }
  }

  public class ReportingEmptyClassFixture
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
