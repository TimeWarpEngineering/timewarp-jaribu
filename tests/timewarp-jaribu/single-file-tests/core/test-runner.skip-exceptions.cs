#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Tests [Skip] attribute behavior and exception handling including runtime exceptions,
// wrapped TargetInvocationExceptions, and async exceptions after await.
#endregion

#region Design
// Naming convention: SUT_Action_Given_Should_Result
// - Namespace = SUT (TestRunner_)
// - Class = Action + Given (SkipExceptions_Given_)
// - Method = Given condition + Should + Result
// Full test name: TestRunner_.SkipExceptions_Given_.SkipAttribute_Should_ReportReason
//
// SkipExceptionsFixture is not registered. SkipExceptions_Given_ drives it with RunTestsAsync.
// A synchronous Task method proves TargetInvocationException is unwrapped to the inner exception.
// A runtime skip carries no tautology finding, whether thrown synchronously or after await.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  sealed class SkipExceptionsCollectingSink : ITestResultSink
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
  public class SkipExceptions_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<SkipExceptions_Given_>();

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task RuntimeSkip_Should_NotHideCleanupFailure()
    {
      SkipExceptionsCollectingSink skipExceptionsCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<SkipCleanupFailureFixture>(skipExceptionsCollectingSink);

      testRunStats.FailedCount.ShouldBe(1);
      testRunStats.SkippedCount.ShouldBe(0);
      TestNodeInfo testNodeInfo = skipExceptionsCollectingSink.Results.Single();
      testNodeInfo.State.ShouldBe(TestNodeState.Error);
      testNodeInfo.Message.ShouldNotBeNull();
      testNodeInfo.Message.ShouldContain("cleanup failed");
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.Skip))]
    [Input(false)]
    [Input(true)]
    public static async Task RuntimeSkip_Should_EndTheBodyAndReportTheReason(bool prove)
    {
      RuntimeSkipFixture.Cleanups = 0;
      SkipExceptionsCollectingSink skipExceptionsCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<RuntimeSkipFixture>(
        skipExceptionsCollectingSink, new TestRunOptions { TautologyOptions = new TautologyOptions(Prove: prove, Strict: prove) });

      testRunStats.TautologyFindings.Count.ShouldBe(0);

      testRunStats.SkippedCount.ShouldBe(2);
      testRunStats.PassedCount.ShouldBe(0);
      testRunStats.FailedCount.ShouldBe(0);
      testRunStats.Success.ShouldBeTrue();
      RuntimeSkipFixture.Cleanups.ShouldBe(2);
      skipExceptionsCollectingSink.Results.Count.ShouldBe(2);
      foreach (TestNodeInfo testNodeInfo in skipExceptionsCollectingSink.Results)
      {
        testNodeInfo.State.ShouldBe(TestNodeState.Skipped);
        testNodeInfo.Tautology.ShouldBeNull();
        testNodeInfo.Message.ShouldBe(testNodeInfo.DisplayName);
        testNodeInfo.Exception.ShouldBeNull();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task SkipAttribute_Should_ReportReason()
    {
      SkipExceptionsFixture.Reset();
      SkipExceptionsCollectingSink skipExceptionsCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<SkipExceptionsFixture>(skipExceptionsCollectingSink);

      testRunStats.SkippedCount.ShouldBe(1);
      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.FailedCount.ShouldBe(3);
      testRunStats.Success.ShouldBeFalse();
      SkipExceptionsFixture.SkipBodyRuns.ShouldBe(0);

      TestNodeInfo testNodeInfo = skipExceptionsCollectingSink.Results.Single(testNodeInfo =>
        testNodeInfo.DisplayName == nameof(SkipExceptionsFixture.SkipAttribute_Should_ReportReason));
      testNodeInfo.State.ShouldBe(TestNodeState.Skipped);
      testNodeInfo.Message.ShouldBe("WIP - Work in progress");
      testNodeInfo.Exception.ShouldBeNull();
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task RuntimeException_Should_FailWithArgumentException()
    {
      SkipExceptionsCollectingSink skipExceptionsCollectingSink = new();
      await TestRunner.RunTestsAsync<SkipExceptionsFixture>(skipExceptionsCollectingSink);

      TestNodeInfo testNodeInfo = skipExceptionsCollectingSink.Results.Single(testNodeInfo =>
        testNodeInfo.DisplayName == nameof(SkipExceptionsFixture.RuntimeException_Should_Fail));
      testNodeInfo.State.ShouldBe(TestNodeState.Failed);
      testNodeInfo.Exception.ShouldNotBeNull();
      testNodeInfo.Exception.ShouldBeOfType<ArgumentException>();
      testNodeInfo.Exception.Message.ShouldContain("Intentional runtime exception");
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task InvocationException_Should_UnwrapAndFail()
    {
      SkipExceptionsCollectingSink skipExceptionsCollectingSink = new();
      await TestRunner.RunTestsAsync<SkipExceptionsFixture>(skipExceptionsCollectingSink);

      TestNodeInfo testNodeInfo = skipExceptionsCollectingSink.Results.Single(testNodeInfo =>
        testNodeInfo.DisplayName == nameof(SkipExceptionsFixture.InvocationException_Should_UnwrapAndFail));
      testNodeInfo.State.ShouldBe(TestNodeState.Failed);
      testNodeInfo.Exception.ShouldNotBeNull();
      testNodeInfo.Exception.ShouldBeOfType<InvalidOperationException>();
      testNodeInfo.Exception.Message.ShouldContain("Inner exception for SKIP-03");
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task AsyncException_Should_FailAfterAwait()
    {
      SkipExceptionsCollectingSink skipExceptionsCollectingSink = new();
      await TestRunner.RunTestsAsync<SkipExceptionsFixture>(skipExceptionsCollectingSink);

      TestNodeInfo testNodeInfo = skipExceptionsCollectingSink.Results.Single(testNodeInfo =>
        testNodeInfo.DisplayName == nameof(SkipExceptionsFixture.AsyncException_Should_FailAfterAwait));
      testNodeInfo.State.ShouldBe(TestNodeState.Failed);
      testNodeInfo.Exception.ShouldNotBeNull();
      testNodeInfo.Exception.ShouldBeOfType<NotSupportedException>();
      testNodeInfo.Exception.Message.ShouldContain("Async exception after await");
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task PassingMethod_Should_NotBeAffectedBySkips()
    {
      SkipExceptionsFixture.Reset();
      SkipExceptionsCollectingSink skipExceptionsCollectingSink = new();
      await TestRunner.RunTestsAsync<SkipExceptionsFixture>(skipExceptionsCollectingSink);

      TestNodeInfo testNodeInfo = skipExceptionsCollectingSink.Results.Single(testNodeInfo =>
        testNodeInfo.DisplayName == nameof(SkipExceptionsFixture.PassingMethod_Should_NotBeAffectedBySkips));
      testNodeInfo.State.ShouldBe(TestNodeState.Passed);
      SkipExceptionsFixture.PassingRuns.ShouldBe(1);
    }
  }

  public class SkipCleanupFailureFixture
  {
    public static Task CleanUp() => throw new InvalidOperationException("cleanup failed");

    public static async Task SkipBody()
    {
      await Task.CompletedTask;
      TestRunner.Skip("unavailable");
    }
  }

  public class RuntimeSkipFixture
  {
    public static int Cleanups;

    public static Task CleanUp()
    {
      Cleanups++;
      return Task.CompletedTask;
    }

    public static Task Synchronous()
    {
      TestRunner.Skip(nameof(Synchronous));
      return Task.CompletedTask;
    }

    public static async Task AfterAwait()
    {
      await Task.Yield();
      TestRunner.Skip(nameof(AfterAwait));
      throw new InvalidOperationException("The body continued after Skip.");
    }
  }

  public class SkipExceptionsFixture
  {
    public static int SkipBodyRuns;
    public static int PassingRuns;

    public static void Reset()
    {
      SkipBodyRuns = 0;
      PassingRuns = 0;
    }

    [Skip("WIP - Work in progress")]
    public static async Task SkipAttribute_Should_ReportReason()
    {
      SkipBodyRuns++;
      await Task.CompletedTask;
    }

    public static async Task RuntimeException_Should_Fail()
    {
      await Task.CompletedTask;
      throw new ArgumentException("Intentional runtime exception for SKIP-02");
    }

    public static Task InvocationException_Should_UnwrapAndFail()
    {
      throw new InvalidOperationException("Inner exception for SKIP-03");
    }

    public static async Task AsyncException_Should_FailAfterAwait()
    {
      await Task.Delay(1);
      throw new NotSupportedException("Async exception after await for SKIP-04");
    }

    public static async Task PassingMethod_Should_NotBeAffectedBySkips()
    {
      PassingRuns++;
      await Task.CompletedTask;
    }
  }
}
