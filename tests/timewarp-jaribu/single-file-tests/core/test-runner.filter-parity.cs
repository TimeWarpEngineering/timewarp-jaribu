#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Discovery and run report the same node ids for every tag, method-name, and uid combination.
#endregion

#region Design
// Fixtures stay unregistered. The matrix calls DiscoverTestCases and RunTestsAsync
// with the same arguments, including a blank tag and a trimmed tag.
// A class tag miss leaves no nodes and runs no hooks.
// JARIBU_FILTER_TAG is saved and restored. Inside this run a null filter does not read it.
// A whitespace JARIBU_FILTER_TAG at depth 0 is covered by mtp-node-identity.cs.

// mtp-node-identity.cs covers a whitespace JARIBU_FILTER_TAG at depth 0.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  using System.Reflection;

[TestTag("Jaribu")]
public class FilterParity_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<FilterParity_Given_>();

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task Combinations_Should_ListTheSameUidsAsTheRun()
  {
    string? previous = Environment.GetEnvironmentVariable("JARIBU_FILTER_TAG");
    try
    {
      Environment.SetEnvironmentVariable("JARIBU_FILTER_TAG", null);
      await AssertMatrixAsync(typeof(ClassFilterParityFixture), ClassUids(), "Alpha");
      await AssertMatrixAsync(typeof(MethodFilterParityFixture), MethodUids(), "Keep");
      await AssertPredicateParityAsync();
    }
    finally
    {
      Environment.SetEnvironmentVariable("JARIBU_FILTER_TAG", previous);
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.DiscoverTestCases))]
  public static async Task ClassTagMiss_Should_OmitEveryMethodWithoutHooks()
  {
    ClassFilterParityFixture.Reset();
    FilterParitySink filterParitySink = new();
    TestRunStats testRunStats = await TestRunner.RunTestsAsync<ClassFilterParityFixture>(filterParitySink, new TestRunOptions { IncludeTags = ["missing"] });

    testRunStats.Success.ShouldBeTrue();
    testRunStats.PassedCount.ShouldBe(0);
    testRunStats.FilteredCount.ShouldBe(4);
    ClassFilterParityFixture.BodyRuns.ShouldBe(0);
    ClassFilterParityFixture.SetupOnceRuns.ShouldBe(0);
    filterParitySink.Results.ShouldBeEmpty();

    List<string> discovered =
    [
      .. TestRunner.DiscoverTestCases(typeof(ClassFilterParityFixture), new TestRunOptions { IncludeTags = ["missing"] }).Select(reportedTestCase => reportedTestCase.Uid)
    ];
    discovered.ShouldBe(CompletedUids(filterParitySink));
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.DiscoverTestCases))]
  public static async Task MethodTagMiss_Should_OmitThatMethodAndRunTheRest()
  {
    MethodFilterParityFixture.Reset();
    FilterParitySink filterParitySink = new();
    TestRunStats testRunStats = await TestRunner.RunTestsAsync<MethodFilterParityFixture>(filterParitySink, new TestRunOptions { IncludeTags = ["Keep"] });

    testRunStats.PassedCount.ShouldBe(4);
    testRunStats.SkippedCount.ShouldBe(0);
    MethodFilterParityFixture.BodyRuns.ShouldBe(4);
    filterParitySink.Results.ShouldNotContain(testNodeInfo => testNodeInfo.DisplayName == nameof(MethodFilterParityFixture.Drop));

    List<string> discovered =
    [
      .. TestRunner.DiscoverTestCases(typeof(MethodFilterParityFixture), new TestRunOptions { IncludeTags = ["Keep"] }).Select(reportedTestCase => reportedTestCase.Uid)
    ];
    discovered.ShouldBe(CompletedUids(filterParitySink));
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.DiscoverTestCases))]
  public static async Task EnvironmentTag_Should_StayOffInsideARunAndLoseToExplicit()
  {
    string? previous = Environment.GetEnvironmentVariable("JARIBU_FILTER_TAG");
    try
    {
      Environment.SetEnvironmentVariable("JARIBU_FILTER_TAG", " Keep ");
      MethodFilterParityFixture.Reset();
      FilterParitySink trimmedFilterParitySink = new();
      TestRunStats trimmedStatsTestRunStats = await TestRunner.RunTestsAsync<MethodFilterParityFixture>(trimmedFilterParitySink);
      trimmedStatsTestRunStats.SkippedCount.ShouldBe(0);
      trimmedStatsTestRunStats.PassedCount.ShouldBe(5);
      MethodFilterParityFixture.BodyRuns.ShouldBe(5);

      List<string> trimmedDiscovered =
      [
        .. TestRunner.DiscoverTestCases(typeof(MethodFilterParityFixture)).Select(reportedTestCase => reportedTestCase.Uid)
      ];
      trimmedDiscovered.ShouldBe(CompletedUids(trimmedFilterParitySink));

      Environment.SetEnvironmentVariable("JARIBU_FILTER_TAG", "missing");
      MethodFilterParityFixture.Reset();
      FilterParitySink explicitTagFilterParitySink = new();
      TestRunStats explicitStatsTestRunStats = await TestRunner.RunTestsAsync<MethodFilterParityFixture>(
        explicitTagFilterParitySink,
        new TestRunOptions { IncludeTags = ["Keep"] });
      explicitStatsTestRunStats.PassedCount.ShouldBe(4);
      explicitStatsTestRunStats.SkippedCount.ShouldBe(0);
      explicitTagFilterParitySink.Results.Count.ShouldBe(4);
      List<string> explicitDiscovered =
      [
        .. TestRunner.DiscoverTestCases(typeof(MethodFilterParityFixture), new TestRunOptions { IncludeTags = ["Keep"] })
          .Select(reportedTestCase => reportedTestCase.Uid)
      ];
      explicitDiscovered.ShouldBe(CompletedUids(explicitTagFilterParitySink));
    }
    finally
    {
      Environment.SetEnvironmentVariable("JARIBU_FILTER_TAG", previous);
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.DiscoverTestCases))]
  public static async Task InheritedClassTag_Should_OmitWhenTheBaseTagMisses()
  {
    FilterParitySink matchedFilterParitySink = new();
    TestRunStats matchedStatsTestRunStats = await TestRunner.RunTestsAsync<DerivedFilterParityFixture>(matchedFilterParitySink, new TestRunOptions { IncludeTags = ["Suite"] });
    matchedStatsTestRunStats.PassedCount.ShouldBe(1);
    matchedStatsTestRunStats.SkippedCount.ShouldBe(0);

    FilterParitySink missedFilterParitySink = new();
    TestRunStats missedStatsTestRunStats = await TestRunner.RunTestsAsync<DerivedFilterParityFixture>(missedFilterParitySink, new TestRunOptions { IncludeTags = ["missing"] });
    missedStatsTestRunStats.PassedCount.ShouldBe(0);
    missedStatsTestRunStats.SkippedCount.ShouldBe(0);
    missedFilterParitySink.Results.ShouldBeEmpty();

    List<string> discovered =
    [
      .. TestRunner.DiscoverTestCases(typeof(DerivedFilterParityFixture), new TestRunOptions { IncludeTags = ["missing"] }).Select(reportedTestCase => reportedTestCase.Uid)
    ];
    discovered.ShouldBe(CompletedUids(missedFilterParitySink));
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.DiscoverTestCases))]
  public static async Task MixedCases_Should_SelectEachCaseOnceBeforeExecution()
  {
    MixedPlanFixture.BodyRuns = 0;
    List<string> selected = [];
    TestRunOptions testRunOptions = new()
    {
      ExcludeTags = ["Drop"],
      CasePredicate = reportedTestCase =>
      {
        MixedPlanFixture.BodyRuns.ShouldBe(0);
        selected.Add(reportedTestCase.Uid);
        return reportedTestCase.InputOrdinal != 0;
      }
    };
    List<string> discovered =
    [
      .. TestRunner.DiscoverTestCases(typeof(MixedPlanFixture), testRunOptions).Select(reportedTestCase => reportedTestCase.Uid)
    ];
    selected.Count.ShouldBe(4);
    selected.Distinct().Count().ShouldBe(4);
    string[] candidates = [.. selected];
    selected.Clear();

    FilterParitySink filterParitySink = new();
    TestRunStats testRunStats = await TestRunner.RunTestsAsync<MixedPlanFixture>(filterParitySink, testRunOptions);
    selected.ShouldBe(candidates);
    CompletedUids(filterParitySink).ShouldBe(discovered);
    testRunStats.FilteredCount.ShouldBe(1);
    MixedPlanFixture.BodyRuns.ShouldBe(1);
    filterParitySink.Results.Single(testNodeInfo => testNodeInfo.State == TestNodeState.Passed).Uid.ShouldEndWith("[1]");
    filterParitySink.Results.Single(testNodeInfo => testNodeInfo.State == TestNodeState.Skipped).Message.ShouldBe("held");
    filterParitySink.Results.Single(testNodeInfo => testNodeInfo.State == TestNodeState.Error).Message.ShouldNotBeNull().ShouldContain(nameof(TimeoutAttribute));
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task InvalidHook_Should_RejectListedRowsAndKeepAttributeErrors()
  {
    FilterParitySink filterParitySink = new();
    List<string> discovered =
    [
      .. TestRunner.DiscoverTestCases(typeof(InvalidPlanHookFixture)).Select(reportedTestCase => reportedTestCase.Uid)
    ];
    TestRunStats testRunStats = await TestRunner.RunTestsAsync<InvalidPlanHookFixture>(filterParitySink);
    CompletedUids(filterParitySink).ShouldBe(discovered);
    testRunStats.FailedCount.ShouldBe(4);
    filterParitySink.Results.ShouldAllBe(testNodeInfo => testNodeInfo.State == TestNodeState.Error);
    filterParitySink.Results.Count(testNodeInfo => testNodeInfo.Message?.Contains("Setup", StringComparison.Ordinal) == true).ShouldBe(3);
    filterParitySink.Results.Single(testNodeInfo => testNodeInfo.DisplayName == nameof(InvalidPlanHookFixture.Bad))
      .Message.ShouldNotBeNull().ShouldContain(nameof(TimeoutAttribute));
  }

  private static async Task AssertMatrixAsync(Type type, string?[] uids, string nameFragment)
  {
    string?[] tags = [null, "Suite", "suite", "missing", "  ", " Suite ", "Keep", "Drop"];
    string?[] names = [null, nameFragment, "Rows", "Numbers", "no-such-method"];
    foreach (string? tag in tags)
    {
      foreach (string? name in names)
      {
        foreach (string? uid in uids)
        {
          await AssertSameUidsAsync(type, tag, name, uid, methodPredicate: null);
        }
      }
    }
  }

  private static async Task AssertPredicateParityAsync()
  {
    await AssertSameUidsAsync(
      typeof(ClassFilterParityFixture),
      filterTag: "Suite",
      methodNameContains: null,
      uid: null,
      methodPredicate: methodInfo => methodInfo.Name == nameof(ClassFilterParityFixture.Alpha));
    await AssertSameUidsAsync(
      typeof(MethodFilterParityFixture),
      filterTag: "Keep",
      methodNameContains: "e",
      uid: MethodUid(typeof(MethodFilterParityFixture), nameof(MethodFilterParityFixture.Keep)),
      methodPredicate: methodInfo => methodInfo.Name.Contains('e'));
    await AssertSameUidsAsync(
      typeof(ClassFilterParityFixture),
      filterTag: "missing",
      methodNameContains: "Rows",
      uid: MethodUid(typeof(ClassFilterParityFixture), nameof(ClassFilterParityFixture.Rows)),
      methodPredicate: methodInfo => methodInfo.Name.Contains("Row", StringComparison.Ordinal));
  }

  private static async Task AssertSameUidsAsync(
    Type type,
    string? filterTag,
    string? methodNameContains,
    string? uid,
    Func<MethodInfo, bool>? methodPredicate)
  {
    Func<ReportedTestCase, bool>? casePredicate = uid is null
      ? null
      : reportedTestCase => string.Equals(reportedTestCase.Uid, uid, StringComparison.Ordinal);

    TestRunOptions testRunOptions = new()
    {
      IncludeTags = filterTag is null ? null : [filterTag],
      MethodNameContains = methodNameContains,
      MethodPredicate = methodPredicate,
      CasePredicate = casePredicate
    };
    List<string> discovered =
    [
      .. TestRunner.DiscoverTestCases(type, testRunOptions).Select(reportedTestCase => reportedTestCase.Uid)
    ];

    FilterParitySink filterParitySink = new();
    await TestRunner.RunTestsAsync(type, filterParitySink, testRunOptions);

    List<string> ran = [.. filterParitySink.Results.Select(testNodeInfo => testNodeInfo.Uid)];
    ran.ShouldBe(
      discovered,
      $"tag '{filterTag ?? "<null>"}' name '{methodNameContains ?? "<null>"}' uid '{uid ?? "<null>"}'");
  }

  private static string?[] ClassUids()
  {
    Type type = typeof(ClassFilterParityFixture);
    return
    [
      null,
      MethodUid(type, nameof(ClassFilterParityFixture.Alpha)),
      MethodUid(type, nameof(ClassFilterParityFixture.Rows)),
      $"{MethodUid(type, nameof(ClassFilterParityFixture.Rows))}[0]",
      $"{type.FullName}.Missing"
    ];
  }

  private static string?[] MethodUids()
  {
    Type type = typeof(MethodFilterParityFixture);
    return
    [
      null,
      MethodUid(type, nameof(MethodFilterParityFixture.Keep)),
      MethodUid(type, nameof(MethodFilterParityFixture.Numbers)),
      $"{MethodUid(type, nameof(MethodFilterParityFixture.Numbers))}[0]",
      $"{type.FullName}.Missing"
    ];
  }

  private static string MethodUid(Type type, string name) => $"{type.FullName}.{name}";

  private static List<string> CompletedUids(FilterParitySink filterParitySink) => [.. filterParitySink.Results.Select(testNodeInfo => testNodeInfo.Uid)];

  private sealed class FilterParitySink : ITestResultSink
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
}

public class MixedPlanFixture
{
  public static int BodyRuns;

  [Input(1)]
  [Input(2)]
  public static Task Rows(int value)
  {
    _ = value;
    BodyRuns++;
    return Task.CompletedTask;
  }

  [Skip("held")]
  [Input(1)]
  [Input(2)]
  public static Task Held(int value) => Rows(value);

  [TestTag("Drop")]
  [Timeout(0)]
  public static Task Bad() => Rows(0);

  [TestTag("Drop")]
  [Input(1)]
  [Input(2)]
  public static Task Removed(int value) => Rows(value);
}

public class InvalidPlanHookFixture
{
  public static void Setup() { }

  [Input(1)]
  [Input(2)]
  public static Task Rows(int value)
  {
    _ = value;
    return Task.CompletedTask;
  }

  [Skip("held")]
  [Input(1)]
  [Input(2)]
  public static Task Held(int value) => Rows(value);

  [Timeout(0)]
  public static Task Bad() => Task.CompletedTask;
}

[TestTag("Suite")]
public class ClassFilterParityFixture
{
  public static int BodyRuns;
  public static int SetupOnceRuns;

  public static void Reset()
  {
    BodyRuns = 0;
    SetupOnceRuns = 0;
  }

  public static async Task SetupOnce()
  {
    SetupOnceRuns++;
    await Task.CompletedTask;
  }

  public static async Task Alpha()
  {
    BodyRuns++;
    await Task.CompletedTask;
  }

  [TestTag("Other")]
  public static async Task Beta()
  {
    BodyRuns++;
    await Task.CompletedTask;
  }

  [Input("a")]
  [Input("b")]
  public static async Task Rows(string value)
  {
    _ = value;
    BodyRuns++;
    await Task.CompletedTask;
  }

  [Skip("held")]
  public static async Task Held()
  {
    BodyRuns++;
    await Task.CompletedTask;
  }
}

public class MethodFilterParityFixture
{
  public static int BodyRuns;

  public static void Reset() => BodyRuns = 0;

  [TestTag("Keep")]
  public static async Task Keep()
  {
    BodyRuns++;
    await Task.CompletedTask;
  }

  [TestTag("Drop")]
  public static async Task Drop()
  {
    BodyRuns++;
    await Task.CompletedTask;
  }

  public static async Task Plain()
  {
    BodyRuns++;
    await Task.CompletedTask;
  }

  [Input(1)]
  [Input(2)]
  public static async Task Numbers(int value)
  {
    _ = value;
    BodyRuns++;
    await Task.CompletedTask;
  }
}

[TestTag("Suite")]
public class TaggedBaseFixture;

public class DerivedFilterParityFixture : TaggedBaseFixture
{
  public static async Task Child()
  {
    await Task.CompletedTask;
  }
}
}
