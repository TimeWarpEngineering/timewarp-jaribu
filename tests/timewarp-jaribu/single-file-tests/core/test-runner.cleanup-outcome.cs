#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Proves a throwing per-test CleanUp keeps the body outcome (fail or timeout)
// and still surfaces the cleanup failure.
#endregion

#region Design
// Nested fixtures are driven by RunTestsAsync. Only CleanupOutcome_Given_ registers,
// so the failing fixtures are not top-level CI tests.
// An async body failure is Failed, the same as a synchronous one.
// A passing body becomes Error, and its message starts with CleanUp.

// Awaited async exceptions are Failed. CleanUp must not replace that state or exception.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  sealed class CleanupOutcomeCollectingSink : ITestResultSink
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
  public class CleanupOutcome_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<CleanupOutcome_Given_>();

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task BodyFailure_Should_KeepBodyExceptionWhenCleanUpThrows()
    {
      CleanupOutcomeCollectingSink cleanupOutcomeCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<CleanupOutcomeBodyFailFixture>(cleanupOutcomeCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBe(1);

      TestNodeInfo testNodeInfo = cleanupOutcomeCollectingSink.Results.Single();
      testNodeInfo.State.ShouldBe(TestNodeState.Failed);
      testNodeInfo.Exception.ShouldBeOfType<ArgumentException>();
      testNodeInfo.Exception.Message.ShouldBe("body boom");
      testNodeInfo.Message.ShouldNotBeNull();
      testNodeInfo.Message.ShouldContain("body boom");
      testNodeInfo.Message.ShouldContain("cleanup boom");
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Timeout_Should_StayTimeoutWhenCleanUpThrows()
    {
      CleanupOutcomeTimeoutFixture.CleanUpCount = 0;
      CleanupOutcomeCollectingSink cleanupOutcomeCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<CleanupOutcomeTimeoutFixture>(cleanupOutcomeCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBe(1);
      CleanupOutcomeTimeoutFixture.CleanUpCount.ShouldBe(1);

      TestNodeInfo testNodeInfo = cleanupOutcomeCollectingSink.Results.Single();
      testNodeInfo.State.ShouldBe(TestNodeState.Timeout);
      testNodeInfo.Exception.ShouldBeOfType<TimeoutException>();
      testNodeInfo.Message.ShouldNotBeNull();
      testNodeInfo.Message.ShouldContain("Timeout");
      testNodeInfo.Message.ShouldContain("cleanup boom");
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task SyncBodyFailure_Should_StayFailedWhenCleanUpThrows()
    {
      CleanupOutcomeCollectingSink cleanupOutcomeCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<CleanupOutcomeSyncFailFixture>(cleanupOutcomeCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBe(1);

      TestNodeInfo testNodeInfo = cleanupOutcomeCollectingSink.Results.Single();
      testNodeInfo.State.ShouldBe(TestNodeState.Failed);
      testNodeInfo.Exception.ShouldBeOfType<ArgumentException>();
      testNodeInfo.Exception.Message.ShouldBe("body boom");
      testNodeInfo.Message.ShouldNotBeNull();
      testNodeInfo.Message.ShouldContain("cleanup boom");
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task PassingBody_Should_BecomeErrorWhenCleanUpThrows()
    {
      CleanupOutcomeCollectingSink cleanupOutcomeCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<CleanupOutcomePassFixture>(cleanupOutcomeCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBe(1);

      TestNodeInfo testNodeInfo = cleanupOutcomeCollectingSink.Results.Single();
      testNodeInfo.State.ShouldBe(TestNodeState.Error);
      testNodeInfo.Exception.ShouldBeOfType<InvalidOperationException>();
      testNodeInfo.Exception.Message.ShouldBe("cleanup boom");
      testNodeInfo.Message.ShouldNotBeNull();
      testNodeInfo.Message.ShouldStartWith("CleanUp ");
      testNodeInfo.Message.ShouldContain("cleanup boom");
    }
  }

  public class CleanupOutcomeBodyFailFixture
  {
    public static async Task CleanUp()
    {
      throw new InvalidOperationException("cleanup boom");
    }

    public static async Task OnlyTest()
    {
      throw new ArgumentException("body boom");
    }
  }

  public class CleanupOutcomeTimeoutFixture
  {
    public static int CleanUpCount;

    public static async Task CleanUp()
    {
      CleanUpCount++;
      throw new InvalidOperationException("cleanup boom");
    }

    [Timeout(100)]
    public static async Task OnlyTest()
    {
      await Task.Delay(TimeSpan.FromSeconds(2));
    }
  }

  public class CleanupOutcomeSyncFailFixture
  {
    public static async Task CleanUp()
    {
      throw new InvalidOperationException("cleanup boom");
    }

    public static Task OnlyTest()
    {
      throw new ArgumentException("body boom");
    }
  }

  public class CleanupOutcomePassFixture
  {
    public static async Task CleanUp()
    {
      throw new InvalidOperationException("cleanup boom");
    }

    public static async Task OnlyTest()
    {
      await Task.CompletedTask;
    }
  }
}
