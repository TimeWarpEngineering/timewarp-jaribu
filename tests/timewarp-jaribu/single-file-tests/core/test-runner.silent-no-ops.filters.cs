#region Purpose
// Overloaded near-misses, selection filters on empty classes, and synthetic node identity.
#endregion

#region Design
// Fixtures stay unregistered. Strict mode must report one Error per overload
// and must not throw when two public methods share a synthetic node name.
// A method predicate or case predicate that selects nothing omits strict
// near-miss Error nodes. A method-name filter still reports them.
// why: task 044 review round 1
// why: task 044 review round 2, M5
#endregion

namespace TestRunner_;

public partial class SilentNoOps_Given_
{
  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task OverloadedNearMiss_Should_ReportEachError()
  {
    System.Reflection.MethodInfo taskOfIntMethodInfo = typeof(OverloadedNearMissFixture).GetMethod(
      nameof(OverloadedNearMissFixture.Bar),
      Type.EmptyTypes)!;
    System.Reflection.MethodInfo valueTaskMethodInfo = typeof(OverloadedNearMissFixture).GetMethod(
      nameof(OverloadedNearMissFixture.Bar),
      [typeof(int)])!;

    SilentNoOpsCollectingSink currentSilentNoOpsCollectingSink = new();
    TestRunStats currentTestRunStats = await TestRunner.RunTestsAsync<OverloadedNearMissFixture>(
      currentSilentNoOpsCollectingSink,
      new TestRunOptions { StrictSignatures = true });

    currentTestRunStats.Success.ShouldBeFalse();
    currentTestRunStats.PassedCount.ShouldBe(1);
    TestNodeInfo[] errors = [.. currentSilentNoOpsCollectingSink.Results.Where(testNodeInfo => testNodeInfo.State == TestNodeState.Error)];
    errors.Length.ShouldBe(2);
    errors.Select(testNodeInfo => testNodeInfo.Uid).Distinct().Count().ShouldBe(2);
    errors.ShouldContain(testNodeInfo => taskOfIntMethodInfo.Equals(testNodeInfo.Method) && testNodeInfo.Uid.Contains("#near-miss-", StringComparison.Ordinal));
    errors.ShouldContain(testNodeInfo => valueTaskMethodInfo.Equals(testNodeInfo.Method) && testNodeInfo.Uid.Contains("#near-miss-", StringComparison.Ordinal));

    SilentNoOpsCollectingSink besideInputSilentNoOpsCollectingSink = new();
    TestRunStats inputStatsTestRunStats = await TestRunner.RunTestsAsync<NearMissBesideInputFixture>(
      besideInputSilentNoOpsCollectingSink,
      new TestRunOptions { StrictSignatures = true });
    inputStatsTestRunStats.PassedCount.ShouldBe(1);
    TestNodeInfo inputErrorTestNodeInfo = besideInputSilentNoOpsCollectingSink.Results.Single(testNodeInfo => testNodeInfo.State == TestNodeState.Error);
    inputErrorTestNodeInfo.Uid.ShouldContain("#near-miss-");
    inputErrorTestNodeInfo.Method!.ReturnType.ShouldBe(typeof(Task<int>));
    besideInputSilentNoOpsCollectingSink.Results.Single(testNodeInfo => testNodeInfo.State == TestNodeState.Passed).Uid.ShouldContain("[0]");

    SilentNoOpsCollectingSink filteredSilentNoOpsCollectingSink = new();
    TestRunStats filteredStatsTestRunStats = await TestRunner.RunTestsAsync<NearMissBesideFilteredFixture>(
      filteredSilentNoOpsCollectingSink,
      new TestRunOptions { MethodNameContains = "Keep", StrictSignatures = true });
    filteredStatsTestRunStats.PassedCount.ShouldBe(1);
    TestNodeInfo filteredErrorTestNodeInfo = filteredSilentNoOpsCollectingSink.Results.Single(testNodeInfo => testNodeInfo.State == TestNodeState.Error);
    filteredErrorTestNodeInfo.Method!.GetParameters().Length.ShouldBe(1);
    filteredErrorTestNodeInfo.Uid.ShouldNotBe($"{typeof(NearMissBesideFilteredFixture).FullName}.Bar");
    filteredErrorTestNodeInfo.Uid.ShouldContain("#near-miss-");
    await Task.CompletedTask;
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task SelectionFilter_Should_SkipEmptyRunNodes()
  {
    SilentNoOpsCollectingSink byNameSilentNoOpsCollectingSink = new();
    TestRunStats byNameStatsTestRunStats = await TestRunner.RunTestsAsync<EmptyRegistrationMarker>(
      byNameSilentNoOpsCollectingSink,
      new TestRunOptions { MethodNameContains = "missing" });
    byNameStatsTestRunStats.Success.ShouldBeTrue();
    byNameSilentNoOpsCollectingSink.Results.ShouldBeEmpty();

    SilentNoOpsCollectingSink byCaseSilentNoOpsCollectingSink = new();
    TestRunStats byCaseStatsTestRunStats = await TestRunner.RunTestsAsync<EmptyRegistrationMarker>(
      byCaseSilentNoOpsCollectingSink,
      new TestRunOptions { CasePredicate = _ => false });
    byCaseStatsTestRunStats.Success.ShouldBeTrue();
    byCaseSilentNoOpsCollectingSink.Results.ShouldBeEmpty();

    SilentNoOpsCollectingSink hookSilentNoOpsCollectingSink = new();
    TestRunStats hookStatsTestRunStats = await TestRunner.RunTestsAsync<EmptyBadHookFixture>(
      hookSilentNoOpsCollectingSink,
      new TestRunOptions { MethodNameContains = "missing" });
    hookStatsTestRunStats.Success.ShouldBeTrue();
    hookSilentNoOpsCollectingSink.Results.ShouldBeEmpty();

    SilentNoOpsCollectingSink namedSilentNoOpsCollectingSink = new();
    TestRunStats namedStatsTestRunStats = await TestRunner.RunTestsAsync<AmbiguousEmptyNameFixture>(namedSilentNoOpsCollectingSink);
    namedStatsTestRunStats.Success.ShouldBeFalse();
    TestNodeInfo noTestsTestNodeInfo = namedSilentNoOpsCollectingSink.Results.Single();
    noTestsTestNodeInfo.DisplayName.ShouldBe("NoTests");
    noTestsTestNodeInfo.Method.ShouldBeNull();
    noTestsTestNodeInfo.State.ShouldBe(TestNodeState.Error);

    SilentNoOpsCollectingSink hookNameSilentNoOpsCollectingSink = new();
    TestRunStats hookNameStatsTestRunStats = await TestRunner.RunTestsAsync<AmbiguousHookSignatureNameFixture>(hookNameSilentNoOpsCollectingSink);
    hookNameStatsTestRunStats.Success.ShouldBeFalse();
    TestNodeInfo hookNodeTestNodeInfo = hookNameSilentNoOpsCollectingSink.Results.Single();
    hookNodeTestNodeInfo.DisplayName.ShouldBe("HookSignature");
    hookNodeTestNodeInfo.Method.ShouldBeNull();
    hookNodeTestNodeInfo.State.ShouldBe(TestNodeState.Error);
    await Task.CompletedTask;
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task StrictPredicate_Should_SkipUnselectedNearMiss()
  {
    SilentNoOpsCollectingSink byCaseSilentNoOpsCollectingSink = new();
    TestRunStats byCaseStatsTestRunStats = await TestRunner.RunTestsAsync<NearMissBesideRealFixture>(
      byCaseSilentNoOpsCollectingSink,
      new TestRunOptions { CasePredicate = _ => false, StrictSignatures = true });
    byCaseStatsTestRunStats.Success.ShouldBeTrue();
    byCaseStatsTestRunStats.TotalTests.ShouldBe(0);
    byCaseSilentNoOpsCollectingSink.Results.ShouldBeEmpty();
    byCaseStatsTestRunStats.SignatureWarnings.ShouldNotBeEmpty();

    SilentNoOpsCollectingSink byMethodSilentNoOpsCollectingSink = new();
    TestRunStats byMethodStatsTestRunStats = await TestRunner.RunTestsAsync<NearMissBesideRealFixture>(
      byMethodSilentNoOpsCollectingSink,
      new TestRunOptions { MethodPredicate = _ => false, StrictSignatures = true });
    byMethodStatsTestRunStats.Success.ShouldBeTrue();
    byMethodSilentNoOpsCollectingSink.Results.ShouldBeEmpty();

    SilentNoOpsCollectingSink selectedSilentNoOpsCollectingSink = new();
    TestRunStats selectedStatsTestRunStats = await TestRunner.RunTestsAsync<NearMissBesideRealFixture>(
      selectedSilentNoOpsCollectingSink,
      new TestRunOptions { CasePredicate = reportedTestCase => reportedTestCase.Method.Name == nameof(NearMissBesideRealFixture.Real), StrictSignatures = true });
    selectedStatsTestRunStats.PassedCount.ShouldBe(1);
    selectedStatsTestRunStats.Success.ShouldBeFalse();
    selectedSilentNoOpsCollectingSink.Results.Count(testNodeInfo => testNodeInfo.State == TestNodeState.Error).ShouldBe(5);

    SilentNoOpsCollectingSink byNameSilentNoOpsCollectingSink = new();
    TestRunStats byNameStatsTestRunStats = await TestRunner.RunTestsAsync<NearMissBesideFilteredFixture>(
      byNameSilentNoOpsCollectingSink,
      new TestRunOptions { MethodNameContains = "missing", StrictSignatures = true });
    byNameStatsTestRunStats.Success.ShouldBeFalse();
    byNameSilentNoOpsCollectingSink.Results.Count(testNodeInfo => testNodeInfo.State == TestNodeState.Error).ShouldBe(1);
    byNameSilentNoOpsCollectingSink.Results.ShouldNotContain(testNodeInfo => testNodeInfo.DisplayName == "NoTests");
    await Task.CompletedTask;
  }
}

public class OverloadedNearMissFixture
{
  public static async Task Real()
  {
    await Task.CompletedTask;
  }

  public static Task<int> Bar() => Task.FromResult(1);

  public static ValueTask Bar(int value)
  {
    _ = value;
    return ValueTask.CompletedTask;
  }
}

public class NearMissBesideInputFixture
{
  [Input(1)]
  public static async Task Foo(int value)
  {
    _ = value;
    await Task.CompletedTask;
  }

  public static Task<int> Foo() => Task.FromResult(1);
}

public class NearMissBesideFilteredFixture
{
  public static async Task Keep()
  {
    await Task.CompletedTask;
  }

  public static async Task Bar()
  {
    await Task.CompletedTask;
  }

  public static ValueTask Bar(int value)
  {
    _ = value;
    return ValueTask.CompletedTask;
  }
}

public class AmbiguousEmptyNameFixture
{
  public static void NoTests()
  {
  }

  public static void NoTests(int value)
  {
    _ = value;
  }
}

public class AmbiguousHookSignatureNameFixture
{
  public static void Setup()
  {
  }

  public static void HookSignature()
  {
  }

  public static void HookSignature(int value)
  {
    _ = value;
  }
}
