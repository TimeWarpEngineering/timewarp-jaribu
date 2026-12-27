#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Tests filtering by case-insensitive method name substring and method predicate.
#endregion

#region Design
// Naming convention: SUT_Action_Given_Should_Result
// - Namespace = SUT (TestRunner_)
// - Class = Action + Given (TagFiltering_Given_)
// - Method = Given condition + Should + Result
// Full test name: TestRunner_.TagFiltering_Given_.MethodNameContains_Should_OmitNonMatches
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

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task MethodNameContains_Should_OmitNonMatches()
    {
      MethodFilterFixture.Reset();
      MethodFilterCollectingSink methodFilterCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<MethodFilterFixture>(
        methodFilterCollectingSink,
        new TestRunOptions { MethodNameContains = "Alpha" });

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
        new TestRunOptions { MethodNameContains = "beta" });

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
        new TestRunOptions { MethodPredicate = methodInfo => methodInfo.Name == nameof(MethodFilterFixture.AlphaTest) });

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
