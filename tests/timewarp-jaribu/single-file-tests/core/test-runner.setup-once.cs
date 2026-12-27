#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:include test-runner.setup-once.fixtures.cs
#:include test-runner.setup-once.inheritance.cs

#region Purpose
// Tests class-scoped SetupOnce / CleanUpOnce fixture hooks: once-only invoke,
// lazy skip/tag filter, failure fan-out, synthetic CleanUpOnce failure, signature
// validation, discovery exclusion, coexistence with per-test Setup/CleanUp,
// parameterized once-count, and RunSingleTestAsync bypass.
#endregion

#region Design
// Naming convention: SUT_Action_Given_Should_Result
// - Namespace = SUT (TestRunner_)
// - Class = Action + Given (SetupOnce_Given_)
// - Method = Given condition + Should + Result
// Full test name: TestRunner_.SetupOnce_Given_.OnceOnly_Should_InvokeHooksOnce
//
// Nested fixture classes are driven via RunTestsAsync / RunSingleTestAsync and
// must NOT register via ModuleInitializer (only this meta-test class registers).
// Sink name is unique to avoid clashing with CollectingSink in multi-mode.
// Scenario fixtures and inheritance fixtures live in sibling files so each
// file stays within the line cap. Single-file runs include those siblings.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  using System.Reflection;

  sealed class SetupOnceCollectingSink : ITestResultSink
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
  public class SetupOnce_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<SetupOnce_Given_>();

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task OnceOnly_Should_InvokeHooksOnceAndCleanupOnPass()
    {
      OnceOnlyFixture.Reset();
      SetupOnceCollectingSink setupOnceCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<OnceOnlyFixture>(setupOnceCollectingSink);

      testRunStats.Success.ShouldBeTrue();
      testRunStats.PassedCount.ShouldBe(2);
      OnceOnlyFixture.SetupOnceCount.ShouldBe(1);
      OnceOnlyFixture.CleanUpOnceCount.ShouldBe(1);
      OnceOnlyFixture.BodyCount.ShouldBe(2);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task CleanupAfterFailures_Should_StillRunCleanUpOnce()
    {
      CleanupAfterFailFixture.Reset();
      SetupOnceCollectingSink setupOnceCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<CleanupAfterFailFixture>(setupOnceCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBe(1);
      testRunStats.PassedCount.ShouldBe(1);
      CleanupAfterFailFixture.SetupOnceCount.ShouldBe(1);
      CleanupAfterFailFixture.CleanUpOnceCount.ShouldBe(1);
      CleanupAfterFailFixture.BodyCount.ShouldBe(2);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task LazyAllSkip_Should_NotInvokeHooks()
    {
      AllSkipFixture.Reset();
      SetupOnceCollectingSink setupOnceCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<AllSkipFixture>(setupOnceCollectingSink);

      testRunStats.Success.ShouldBeTrue();
      testRunStats.SkippedCount.ShouldBe(2);
      testRunStats.PassedCount.ShouldBe(0);
      AllSkipFixture.SetupOnceCount.ShouldBe(0);
      AllSkipFixture.CleanUpOnceCount.ShouldBe(0);
      AllSkipFixture.BodyCount.ShouldBe(0);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task LazyAllTagFiltered_Should_NotInvokeHooks()
    {
      AllTagFilteredFixture.Reset();
      SetupOnceCollectingSink setupOnceCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<AllTagFilteredFixture>(setupOnceCollectingSink, new TestRunOptions { IncludeTags = ["never-match"] });

      testRunStats.Success.ShouldBeTrue();
      testRunStats.SkippedCount.ShouldBe(2);
      AllTagFilteredFixture.SetupOnceCount.ShouldBe(0);
      AllTagFilteredFixture.CleanUpOnceCount.ShouldBe(0);
      AllTagFilteredFixture.BodyCount.ShouldBe(0);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task SetupOnceFailure_Should_FanOutFailedAndSkipBodies()
    {
      SetupOnceFailureFixture.Reset();
      SetupOnceCollectingSink setupOnceCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<SetupOnceFailureFixture>(setupOnceCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBe(2);
      testRunStats.PassedCount.ShouldBe(0);
      SetupOnceFailureFixture.SetupOnceCount.ShouldBe(1);
      SetupOnceFailureFixture.CleanUpOnceCount.ShouldBe(1);
      SetupOnceFailureFixture.BodyCount.ShouldBe(0);
      setupOnceCollectingSink.Results.Count.ShouldBe(2);
      foreach (TestNodeInfo testNodeInfo in setupOnceCollectingSink.Results)
      {
        testNodeInfo.State.ShouldBe(TestNodeState.Failed);
        testNodeInfo.Exception.ShouldNotBeNull();
        testNodeInfo.Exception.Message.ShouldContain("SetupOnce boom");
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task CleanUpOnceFailure_Should_EmitSyntheticNodeAndFailGreenRun()
    {
      CleanUpOnceFailureFixture.Reset();
      SetupOnceCollectingSink setupOnceCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<CleanUpOnceFailureFixture>(setupOnceCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.FailedCount.ShouldBe(1);
      CleanUpOnceFailureFixture.SetupOnceCount.ShouldBe(1);
      CleanUpOnceFailureFixture.CleanUpOnceCount.ShouldBe(1);
      CleanUpOnceFailureFixture.BodyCount.ShouldBe(1);

      TestNodeInfo? testNodeInfo = setupOnceCollectingSink.Results.FirstOrDefault(testNodeInfo => testNodeInfo.DisplayName == "CleanUpOnce");
      testNodeInfo.ShouldNotBeNull();
      testNodeInfo.State.ShouldBe(TestNodeState.Failed);
      testNodeInfo.Uid.ShouldBe($"{typeof(CleanUpOnceFailureFixture).FullName}.CleanUpOnce");
      testNodeInfo.Exception.ShouldNotBeNull();
      testNodeInfo.Exception.Message.ShouldContain("CleanUpOnce boom");
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task BadSignatureVoid_Should_FailClassWithoutCleanUpOnce()
    {
      BadSignatureVoidFixture.Reset();
      SetupOnceCollectingSink setupOnceCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<BadSignatureVoidFixture>(setupOnceCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBe(1);
      BadSignatureVoidFixture.BodyCount.ShouldBe(0);
      BadSignatureVoidFixture.CleanUpOnceCount.ShouldBe(0);
      setupOnceCollectingSink.Results[0].State.ShouldBe(TestNodeState.Error);
      setupOnceCollectingSink.Results[0].Exception.ShouldNotBeNull();
      setupOnceCollectingSink.Results[0].Exception!.Message.ShouldContain("public static Task");
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task BadSignaturePrivate_Should_FailClassWithoutCleanUpOnce()
    {
      BadSignaturePrivateFixture.Reset();
      SetupOnceCollectingSink setupOnceCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<BadSignaturePrivateFixture>(setupOnceCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBe(1);
      BadSignaturePrivateFixture.BodyCount.ShouldBe(0);
      BadSignaturePrivateFixture.CleanUpOnceCount.ShouldBe(0);
      setupOnceCollectingSink.Results[0].State.ShouldBe(TestNodeState.Error);
      setupOnceCollectingSink.Results[0].Exception.ShouldNotBeNull();
      setupOnceCollectingSink.Results[0].Exception!.Message.ShouldContain("public static Task");
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.DiscoverTests))]
    public static async Task Discovery_Should_ExcludeOnceHookNames()
    {
      List<string> names = [.. TestRunner.DiscoverTests(typeof(DiscoveryExclusionFixture)).Select(methodInfo => methodInfo.Name)];

      names.ShouldContain("RealTest");
      names.ShouldNotContain("SetupOnce");
      names.ShouldNotContain("CleanUpOnce");
      names.ShouldNotContain("Setup");
      names.ShouldNotContain("CleanUp");
      names.Count.ShouldBe(1);
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task CoexistWithPerTestHooks_Should_CallBothLifetimes()
    {
      CoexistFixture.Reset();
      SetupOnceCollectingSink setupOnceCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<CoexistFixture>(setupOnceCollectingSink);

      testRunStats.Success.ShouldBeTrue();
      testRunStats.PassedCount.ShouldBe(2);
      CoexistFixture.SetupOnceCount.ShouldBe(1);
      CoexistFixture.CleanUpOnceCount.ShouldBe(1);
      CoexistFixture.SetupCount.ShouldBe(2);
      CoexistFixture.CleanUpCount.ShouldBe(2);
      CoexistFixture.BodyCount.ShouldBe(2);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task ParameterizedInputs_Should_InvokeSetupOnceOnce()
    {
      ParameterizedOnceFixture.Reset();
      SetupOnceCollectingSink setupOnceCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<ParameterizedOnceFixture>(setupOnceCollectingSink);

      testRunStats.Success.ShouldBeTrue();
      testRunStats.PassedCount.ShouldBe(2);
      ParameterizedOnceFixture.SetupOnceCount.ShouldBe(1);
      ParameterizedOnceFixture.CleanUpOnceCount.ShouldBe(1);
      ParameterizedOnceFixture.BodyCount.ShouldBe(2);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunSingleTestAsync))]
    public static async Task RunSingleTestAsync_Should_BypassClassHooks()
    {
      BypassFixture.Reset();
      MethodInfo methodInfo = typeof(BypassFixture).GetMethod(nameof(BypassFixture.OnlyTest))!;
      TestNodeInfo testNodeInfo = await TestRunner.RunSingleTestAsync(typeof(BypassFixture), methodInfo);

      testNodeInfo.State.ShouldBe(TestNodeState.Passed);
      BypassFixture.SetupOnceCount.ShouldBe(0);
      BypassFixture.CleanUpOnceCount.ShouldBe(0);
      BypassFixture.BodyCount.ShouldBe(1);
      BypassFixture.SetupCount.ShouldBe(1);
      BypassFixture.CleanUpCount.ShouldBe(1);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Inheritance_DerivedHook_Should_PreferMostDerived()
    {
      DerivedPreferFixture.Reset();
      SetupOnceCollectingSink setupOnceCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<DerivedPreferFixture>(setupOnceCollectingSink);

      testRunStats.Success.ShouldBeTrue();
      DerivedPreferFixture.DerivedSetupOnceCount.ShouldBe(1);
      DerivedPreferFixture.BaseSetupOnceCount.ShouldBe(0);
      DerivedPreferFixture.DerivedCleanUpOnceCount.ShouldBe(1);
      DerivedPreferFixture.BaseCleanUpOnceCount.ShouldBe(0);
      DerivedPreferFixture.BodyCount.ShouldBe(1);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Inheritance_BaseOnlyHook_Should_InvokeOnDerived()
    {
      BaseOnlyHookFixture.Reset();
      SetupOnceCollectingSink setupOnceCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<BaseOnlyHookFixture>(setupOnceCollectingSink);

      testRunStats.Success.ShouldBeTrue();
      BaseOnlyHookFixture.BaseSetupOnceCount.ShouldBe(1);
      BaseOnlyHookFixture.BaseCleanUpOnceCount.ShouldBe(1);
      BaseOnlyHookFixture.BodyCount.ShouldBe(1);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Inheritance_OverloadsOnSameType_Should_FailClass()
    {
      OverloadOnceFixture.Reset();
      SetupOnceCollectingSink setupOnceCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<OverloadOnceFixture>(setupOnceCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBe(1);
      OverloadOnceFixture.BodyCount.ShouldBe(0);
      setupOnceCollectingSink.Results[0].State.ShouldBe(TestNodeState.Error);
      setupOnceCollectingSink.Results[0].Exception.ShouldNotBeNull();
      setupOnceCollectingSink.Results[0].Exception!.Message.ShouldContain("multiple methods named");
    }
  }
}
