#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Tests for the RunTestsAsync sink-based API: structured result collection and stats
#endregion

#region Design
// Naming convention: SUT_Action_Given_Should_Result
// - Namespace = SUT (TestRunner_)
// - Class = Action + Given (StructuredResults_Given_)
// - Method = Given condition + Should + Result
// Full test name: TestRunner_.StructuredResults_Given_.MixedPassFailSkip_Should_ReturnCorrectStats
//
// Uses CollectingSink to capture individual test results and validates
// both aggregated stats and individual test node details.
// Helper classes (CollectingSink, MixedResultsTests, etc.) are test fixtures.

// Test class with mixed results (used by meta-tests above)
// Test class with parameterized tests (used by meta-tests above)
// Test class with all passing tests (used by meta-tests above)
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  sealed class CollectingSink : ITestResultSink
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

  [TestTag("Api")]
  public class StructuredResults_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<StructuredResults_Given_>();

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task MixedPassFailSkip_Should_ReturnCorrectStats()
    {
      CollectingSink collectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<MixedResultsTests>(collectingSink);

      testRunStats.ClassName.ShouldBe("MixedResults");
      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.FailedCount.ShouldBe(1);
      testRunStats.SkippedCount.ShouldBe(1);
      testRunStats.TotalTests.ShouldBe(3);
      testRunStats.Success.ShouldBeFalse();
      collectingSink.Results.Count.ShouldBe(3);
      testRunStats.Duration.ShouldBeGreaterThan(TimeSpan.Zero);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task MixedPassFailSkip_Should_ReturnIndividualDetails()
    {
      CollectingSink collectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<MixedResultsTests>(collectingSink);

      TestNodeInfo? passedResultTestNodeInfo = collectingSink.Results.FirstOrDefault(testNodeInfo => testNodeInfo.State == TestNodeState.Passed);
      passedResultTestNodeInfo.ShouldNotBeNull();
      passedResultTestNodeInfo.DisplayName.ShouldBe("PassingTest");
      passedResultTestNodeInfo.Duration.ShouldNotBeNull();
      passedResultTestNodeInfo.Duration.Value.ShouldBeGreaterThan(TimeSpan.Zero);
      passedResultTestNodeInfo.Message.ShouldBeNull();

      TestNodeInfo? failedResultTestNodeInfo = collectingSink.Results.FirstOrDefault(testNodeInfo => testNodeInfo.State is TestNodeState.Failed or TestNodeState.Error);
      failedResultTestNodeInfo.ShouldNotBeNull();
      failedResultTestNodeInfo.DisplayName.ShouldBe("FailingTest");
      failedResultTestNodeInfo.Message.ShouldNotBeNullOrEmpty();
      failedResultTestNodeInfo.Exception.ShouldNotBeNull();

      TestNodeInfo? skippedResultTestNodeInfo = collectingSink.Results.FirstOrDefault(testNodeInfo => testNodeInfo.State == TestNodeState.Skipped);
      skippedResultTestNodeInfo.ShouldNotBeNull();
      skippedResultTestNodeInfo.DisplayName.ShouldBe("SkippedTest");
      skippedResultTestNodeInfo.Message.ShouldNotBeNullOrEmpty();
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task ParameterizedTests_Should_ReturnParameterDetails()
    {
      CollectingSink collectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<ParameterizedResultTests>(collectingSink);

      collectingSink.Results.Count.ShouldBe(2);

      foreach (TestNodeInfo testNodeInfo in collectingSink.Results)
      {
        testNodeInfo.Parameters.ShouldNotBeNull();
        testNodeInfo.Parameters.Count.ShouldBeGreaterThan(0);
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task AllPassing_Should_SetSuccessTrue()
    {
      CollectingSink collectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<AllPassingResultTests>(collectingSink);

      testRunStats.Success.ShouldBeTrue();
      testRunStats.FailedCount.ShouldBe(0);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task AllPassing_Should_RecordValidStartTime()
    {
      DateTimeOffset beforeTest = DateTimeOffset.Now;
      CollectingSink collectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<AllPassingResultTests>(collectingSink);
      DateTimeOffset afterTest = DateTimeOffset.Now;

      testRunStats.StartTime.ShouldBeGreaterThanOrEqualTo(beforeTest);
      testRunStats.StartTime.ShouldBeLessThanOrEqualTo(afterTest);
    }
  }

  [TestTag("Api")]
  public class MixedResultsTests
  {
    public static async Task PassingTest()
    {
      await Task.CompletedTask;
    }

    public static async Task FailingTest()
    {
      await Task.CompletedTask;
      throw new InvalidOperationException("Intentional failure for testing");
    }

    [Skip("Testing skip functionality")]
    public static async Task SkippedTest()
    {
      await Task.CompletedTask;
    }
  }

  [TestTag("Api")]
  public class ParameterizedResultTests
  {
    [Input("value1", 1)]
    [Input("value2", 2)]
    public static async Task ParamTest(string name, int number)
    {
      WriteLine($"  ParamTest: {name}, {number}");
      await Task.CompletedTask;
    }
  }

  [TestTag("Api")]
  public class AllPassingResultTests
  {
    public static async Task Test1()
    {
      await Task.CompletedTask;
    }

    public static async Task Test2()
    {
      await Task.CompletedTask;
    }
  }
}
