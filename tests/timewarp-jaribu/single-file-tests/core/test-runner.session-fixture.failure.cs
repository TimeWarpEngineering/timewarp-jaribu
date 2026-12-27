#region Purpose
// Session-fixture create and dispose failures, including session-of-one masking
// and concurrent begin/end.
#endregion

#region Design
// Outer session so dispose happens on EndTestSessionAsync (not swallowed by
// RunTestsAsyncCore when reporting test success).
#endregion

namespace TestRunner_;

public partial class SessionFixture_Given_
{
  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task CreateFailure_Should_SurfaceAsTestFailure()
  {
    using IDisposable disposable = TestSession.Enter(null);
    FailingCreateSessionFixture.Reset();
    try
    {
      SessionFixtureCollectingSink sessionFixtureCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<UsesFailingCreateFixture>(sessionFixtureCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBeGreaterThanOrEqualTo(1);
      FailingCreateSessionFixture.CreateCount.ShouldBe(1);
      sessionFixtureCollectingSink.Results.Any(testNodeInfo =>
        testNodeInfo.State == TestNodeState.Error &&
        testNodeInfo.Exception?.Message.Contains("create boom", StringComparison.Ordinal) == true).ShouldBeTrue();
    }
    finally
    {
      FailingCreateSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.BeginTestSession))]
  public static async Task CreateFailure_Should_BeStickyAcrossClassesInSession()
  {
    FailingCreateSessionFixture.Reset();
    try
    {
      SessionFixtureCollectingSink sessionFixtureCollectingSink = new();
      await using TestSession testSession = TestRunner.BeginTestSession();
      try
      {
        TestRunStats firstTestRunStats = await TestRunner.RunTestsAsync<UsesFailingCreateFixture>(sessionFixtureCollectingSink);
        TestRunStats secondTestRunStats = await TestRunner.RunTestsAsync<UsesFailingCreateFixtureB>(sessionFixtureCollectingSink);

        firstTestRunStats.Success.ShouldBeFalse();
        secondTestRunStats.Success.ShouldBeFalse();
        FailingCreateSessionFixture.CreateCount.ShouldBe(1);
      }
      finally
      {
        await TestRunner.EndTestSessionAsync(testSession);
      }
    }
    finally
    {
      FailingCreateSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
  public static async Task DisposeFailure_Should_FailEndSession()
  {
    FailingDisposeSessionFixture.Reset();
    try
    {
      SessionFixtureCollectingSink sessionFixtureCollectingSink = new();
      InvalidOperationException? invalidOperationException = null;

      await using TestSession testSession = TestRunner.BeginTestSession();
      try
      {
        TestRunStats testRunStats = await TestRunner.RunTestsAsync<UsesFailingDisposeFixture>(sessionFixtureCollectingSink);
        testRunStats.Success.ShouldBeTrue();
        FailingDisposeSessionFixture.CreateCount.ShouldBe(1);
        FailingDisposeSessionFixture.DisposeCount.ShouldBe(0);
      }
      finally
      {
        try
        {
          await TestRunner.EndTestSessionAsync(testSession);
        }
        catch (InvalidOperationException exInvalidOperationException)
        {
          invalidOperationException = exInvalidOperationException;
        }
      }

      invalidOperationException.ShouldNotBeNull();
      invalidOperationException.Message.ShouldContain("DisposeAsync");
      FailingDisposeSessionFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      FailingDisposeSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
  public static async Task SessionEndDuringCreate_Should_DisposeOrphanAndThrow()
  {
    BlockedCreateSessionFixture.Reset();
    try
    {
      await using TestSession testSession = TestRunner.BeginTestSession();
      Task<BlockedCreateSessionFixture> getTask = SessionFixture.GetAsync<BlockedCreateSessionFixture>();
      await BlockedCreateSessionFixture.CreateStartedTaskCompletionSource.Task;

      await TestRunner.EndTestSessionAsync(testSession);
      BlockedCreateSessionFixture.ReleaseCreateTaskCompletionSource.SetResult();

      InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(async () => await getTask);
      invalidOperationException.Message.ShouldContain("ended while");
      BlockedCreateSessionFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      BlockedCreateSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task SessionEndDuringCreate_Should_KeepTheRunAlive()
  {
    BlockedCreateSessionFixture.Reset();
    try
    {
      await using TestSession testSession = TestRunner.BeginTestSession();
      SessionFixtureCollectingSink sessionFixtureCollectingSink = new();
      Task<TestRunStats> run = TestRunner.RunTestsAsync<UsesBlockedCreateFromBody>(sessionFixtureCollectingSink);
      await BlockedCreateSessionFixture.CreateStartedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(2));
      await TestRunner.EndTestSessionAsync(testSession);
      BlockedCreateSessionFixture.ReleaseCreateTaskCompletionSource.TrySetResult();
      TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(2));

      testRunStats.Success.ShouldBeTrue();
      BlockedCreateSessionFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      BlockedCreateSessionFixture.ReleaseCreateTaskCompletionSource.TrySetResult();
      BlockedCreateSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task SessionOfOneDisposeFailure_Should_FailRunWithoutThrowing()
  {
    using IDisposable disposable = TestSession.Enter(null);
    FailingDisposeSessionFixture.Reset();
    try
    {
      SessionFixtureCollectingSink sessionFixtureCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<UsesFailingDisposeFixture>(sessionFixtureCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.FailedCount.ShouldBeGreaterThanOrEqualTo(1);
      FailingDisposeSessionFixture.DisposeCount.ShouldBe(1);

      TestNodeInfo bodyTestNodeInfo = sessionFixtureCollectingSink.Results.Single(testNodeInfo => testNodeInfo.DisplayName == "OnlyTest");
      bodyTestNodeInfo.State.ShouldBe(TestNodeState.Passed);

      TestNodeInfo disposeNodeTestNodeInfo = sessionFixtureCollectingSink.Results.Single(testNodeInfo => testNodeInfo.DisplayName == "SessionFixtureDispose");
      disposeNodeTestNodeInfo.State.ShouldBe(TestNodeState.Failed);
      disposeNodeTestNodeInfo.Message.ShouldNotBeNull();
      disposeNodeTestNodeInfo.Message.ShouldContain("dispose boom");
    }
    finally
    {
      FailingDisposeSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTests))]
  public static async Task SessionOfOneDisposeFailure_Should_ReturnExitCodeOne()
  {
    using IDisposable disposable = TestSession.Enter(null);
    FailingDisposeSessionFixture.Reset();
    try
    {
      int exitCode = await TestRunner.RunTests<UsesFailingDisposeFixture>();
      exitCode.ShouldBe(1);
      FailingDisposeSessionFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      FailingDisposeSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task SessionOfOneDisposeFailure_Should_KeepBodyException()
  {
    using IDisposable disposable = TestSession.Enter(null);
    FailingDisposeSessionFixture.Reset();
    try
    {
      SessionFixtureCollectingSink sessionFixtureCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<UsesFailingDisposeAndFailingBody>(sessionFixtureCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      TestNodeInfo testNodeInfo = sessionFixtureCollectingSink.Results.Single(testNodeInfo => testNodeInfo.DisplayName == "OnlyTest");
      testNodeInfo.State.ShouldBe(TestNodeState.Failed);
      testNodeInfo.Exception.ShouldBeOfType<ArgumentException>();
      testNodeInfo.Exception.Message.ShouldBe("body boom");
      sessionFixtureCollectingSink.Results.Any(testNodeInfo => testNodeInfo.DisplayName == "SessionFixtureDispose").ShouldBeTrue();
      FailingDisposeSessionFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      FailingDisposeSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task SessionOfOneDisposeFailure_Should_NotMaskInFlightException()
  {
    using IDisposable disposable = TestSession.Enter(null);
    FailingDisposeSessionFixture.Reset();
    try
    {
      InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(
        () => TestRunner.RunTestsAsync<UsesFailingDisposeFixture>(new SessionDisposeThrowingSink()));
      invalidOperationException.Message.ShouldContain("sink boom");
      FailingDisposeSessionFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      FailingDisposeSessionFixture.Reset();
    }
  }

  [Proves(typeof(SessionFixture), nameof(SessionFixture.GetAsync))]
  public static async Task ConcurrentGet_Should_ShareOneInstance()
  {
    CountingSessionFixture.Reset();
    try
    {
      await using TestSession testSession = TestRunner.BeginTestSession();
      Task<CountingSessionFixture>[] gets =
      [
        SessionFixture.GetAsync<CountingSessionFixture>(),
        SessionFixture.GetAsync<CountingSessionFixture>(),
        SessionFixture.GetAsync<CountingSessionFixture>()
      ];
      CountingSessionFixture[] fixtures = await Task.WhenAll(gets);
      fixtures[0].ShouldBeSameAs(fixtures[1]);
      fixtures[1].ShouldBeSameAs(fixtures[2]);
      CountingSessionFixture.CreateCount.ShouldBe(1);

      await TestRunner.EndTestSessionAsync(testSession);
      CountingSessionFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      CountingSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
  public static async Task ConcurrentEndDuringCreate_Should_DisposeAndLeaveNoLiveInstance()
  {
    BlockedCreateSessionFixture.Reset();
    try
    {
      await using TestSession testSession = TestRunner.BeginTestSession();
      Task<BlockedCreateSessionFixture> getTask = SessionFixture.GetAsync<BlockedCreateSessionFixture>();
      await BlockedCreateSessionFixture.CreateStartedTaskCompletionSource.Task;

      Task endTask = TestRunner.EndTestSessionAsync(testSession);
      BlockedCreateSessionFixture.ReleaseCreateTaskCompletionSource.TrySetResult();
      await endTask;
      try
      {
        BlockedCreateSessionFixture blockedCreateSessionFixture = await getTask;
        blockedCreateSessionFixture.ShouldNotBeNull();
      }
      catch (InvalidOperationException invalidOperationException)
      {
        invalidOperationException.Message.ShouldContain("ended while");
      }

      BlockedCreateSessionFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      BlockedCreateSessionFixture.ReleaseCreateTaskCompletionSource.TrySetResult();
      BlockedCreateSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
  public static async Task ConcurrentBeginEnd_Should_ReturnNestingToZero()
  {
    CountingSessionFixture.Reset();
    try
    {
      Task[] workers = new Task[8];
      for (int index = 0; index < workers.Length; index++)
      {
        workers[index] = Task.Run(async () =>
        {
          for (int step = 0; step < 20; step++)
          {
            await using TestSession workerTestSession = TestRunner.BeginTestSession();
            await Task.Yield();
          }
        });
      }

      await Task.WhenAll(workers);

      await using TestSession testSession = TestRunner.BeginTestSession();
      _ = await SessionFixture.GetAsync<CountingSessionFixture>();
      await TestRunner.EndTestSessionAsync(testSession);
      CountingSessionFixture.CreateCount.ShouldBe(1);
      CountingSessionFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      CountingSessionFixture.Reset();
    }
  }
}
