#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Tests tag-based filtering of test methods including matching, mismatching,
// untagged, case-insensitive, multi-tag, and environment variable filtering.
#endregion

#region Design
// Naming convention: SUT_Action_Given_Should_Result
// - Namespace = SUT (TestRunner_)
// - Class = Action + Given (TagFiltering_Given_)
// - Method = Given condition + Should + Result
// Full test name: TestRunner_.TagFiltering_Given_.MatchingTag_Should_Run
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  [TestTag("Jaribu")]
  public class TagFiltering_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<TagFiltering_Given_>();

    [TestTag("feature1")]
    public static async Task MatchingTag_Should_Run()
    {
      WriteLine("MatchingTag_Should_Run: Running");
      await Task.CompletedTask;
    }

    [TestTag("other")]
    public static async Task MismatchedTag_Should_Skip()
    {
      WriteLine("MismatchedTag_Should_Skip: Should not run");
      await Task.CompletedTask;
    }

    public static async Task UntaggedMethod_Should_RunImplicitly()
    {
      WriteLine("UntaggedMethod_Should_RunImplicitly: Running (implicit)");
      await Task.CompletedTask;
    }

    [TestTag("Feature1")]
    public static async Task CaseInsensitiveTag_Should_Match()
    {
      WriteLine("CaseInsensitiveTag_Should_Match: Running");
      await Task.CompletedTask;
    }

    [TestTag("feature1")]
    [TestTag("extra")]
    public static async Task MultipleTags_Should_MatchAny()
    {
      WriteLine("MultipleTags_Should_MatchAny: Running (multiple tags)");
      await Task.CompletedTask;
    }

    [TestTag("envtag")]
    public static async Task EnvVarFilter_Should_Match()
    {
      WriteLine("EnvVarFilter_Should_Match: Running with env filter");
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task MethodNameContains_Should_OmitNonMatches()
    {
      MethodFilterFixture.Reset();
      MethodFilterCollectingSink methodFilterCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<MethodFilterFixture>(
        methodFilterCollectingSink,
        methodNameContains: "Alpha");

      testRunStats.Success.ShouldBeTrue();
      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.SkippedCount.ShouldBe(0);
      MethodFilterFixture.AlphaCount.ShouldBe(1);
      MethodFilterFixture.BetaCount.ShouldBe(0);
      methodFilterCollectingSink.Results.Count.ShouldBe(1);
      methodFilterCollectingSink.Results[0].DisplayName.ShouldBe(nameof(MethodFilterFixture.AlphaTest));
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task MethodNameContains_Should_MatchCaseInsensitiveSubstring()
    {
      MethodFilterFixture.Reset();
      MethodFilterCollectingSink methodFilterCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<MethodFilterFixture>(
        methodFilterCollectingSink,
        methodNameContains: "beta");

      testRunStats.Success.ShouldBeTrue();
      testRunStats.PassedCount.ShouldBe(1);
      MethodFilterFixture.AlphaCount.ShouldBe(0);
      MethodFilterFixture.BetaCount.ShouldBe(1);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task MethodPredicate_Should_OmitNonMatchesWithoutSkippedNodes()
    {
      MethodFilterFixture.Reset();
      MethodFilterCollectingSink methodFilterCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<MethodFilterFixture>(
        methodFilterCollectingSink,
        methodPredicate: methodInfo => methodInfo.Name == nameof(MethodFilterFixture.AlphaTest));

      testRunStats.Success.ShouldBeTrue();
      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.SkippedCount.ShouldBe(0);
      MethodFilterFixture.AlphaCount.ShouldBe(1);
      MethodFilterFixture.BetaCount.ShouldBe(0);
      methodFilterCollectingSink.Results.Count.ShouldBe(1);
      methodFilterCollectingSink.Results[0].DisplayName.ShouldBe(nameof(MethodFilterFixture.AlphaTest));
    }
  }

  sealed class MethodFilterCollectingSink : ITestResultSink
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

  public class MethodFilterFixture
  {
    public static int AlphaCount;
    public static int BetaCount;

    public static void Reset()
    {
      AlphaCount = 0;
      BetaCount = 0;
    }

    public static async Task AlphaTest()
    {
      AlphaCount++;
      await Task.CompletedTask;
    }

    public static async Task BetaTest()
    {
      BetaCount++;
      await Task.CompletedTask;
    }
  }
}
