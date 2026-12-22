#region Purpose
// Session-fixture create and dispose failures, including session-of-one masking
// and concurrent begin/end.
#endregion

#region Design
// Outer session so dispose happens on EndTestSessionAsync (not swallowed by
// RunTestsAsyncCore when reporting test success).
// The session already ended, or dispose failed after the instance was cleared.
#endregion

namespace TestRunner_;

public partial class SessionFixture_Given_
{
  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task CreateFailure_Should_SurfaceAsTestFailure()
  {
    FailingCreateSessionFixture.Reset();
    TestRunner.ClearRegisteredSessionFixtures();
    TestRunner.RegisterSessionFixture<FailingCreateSessionFixture>();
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
      TestRunner.ClearRegisteredSessionFixtures();
      FailingCreateSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.BeginTestSession))]
  public static async Task CreateFailure_Should_BeStickyAcrossClassesInSession()
  {
    FailingCreateSessionFixture.Reset();
    TestRunner.ClearRegisteredSessionFixtures();
    TestRunner.RegisterSessionFixture<FailingCreateSessionFixture>();
    try
    {
      SessionFixtureCollectingSink sessionFixtureCollectingSink = new();
      TestRunner.BeginTestSession();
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
        await TestRunner.EndTestSessionAsync();
      }
    }
    finally
    {
      TestRunner.ClearRegisteredSessionFixtures();
      FailingCreateSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
  public static async Task DisposeFailure_Should_FailEndSession()
  {
    await ClearLiveSessionFixturesAsync();
    FailingDisposeSessionFixture.Reset();
    TestRunner.RegisterSessionFixture<FailingDisposeSessionFixture>();
    try
    {
      SessionFixtureCollectingSink sessionFixtureCollectingSink = new();
      InvalidOperationException? invalidOperationException = null;

      TestRunner.BeginTestSession();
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
          await TestRunner.EndTestSessionAsync();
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
      TestRunner.ClearRegisteredSessionFixtures();
      FailingDisposeSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
  public static async Task SessionEndDuringCreate_Should_DisposeOrphanAndThrow()
  {
    await ClearLiveSessionFixturesAsync();
    BlockedCreateSessionFixture.Reset();
    TestRunner.RegisterSessionFixture<BlockedCreateSessionFixture>();
    try
    {
      TestRunner.BeginTestSession();
      Task<BlockedCreateSessionFixture> getTask = SessionFixture.GetAsync<BlockedCreateSessionFixture>();
      await BlockedCreateSessionFixture.CreateStartedTaskCompletionSource.Task;

      await TestRunner.EndTestSessionAsync();
      BlockedCreateSessionFixture.ReleaseCreateTaskCompletionSource.SetResult();

      InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(async () => await getTask);
      invalidOperationException.Message.ShouldContain("ended while");
      BlockedCreateSessionFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      TestRunner.ClearRegisteredSessionFixtures();
      BlockedCreateSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task SessionEndDuringCreate_Should_ReportErrorFromTheBody()
  {
    BlockedCreateSessionFixture.Reset();
    TestRunner.ClearRegisteredSessionFixtures();
    TestRunner.RegisterSessionFixture<BlockedCreateSessionFixture>();
    try
    {
      TestRunner.BeginTestSession();
      SessionFixtureCollectingSink sessionFixtureCollectingSink = new();
      Task<TestRunStats> run = TestRunner.RunTestsAsync<UsesBlockedCreateFromBody>(sessionFixtureCollectingSink);
      await BlockedCreateSessionFixture.CreateStartedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(2));
      await TestRunner.EndTestSessionAsync();
      BlockedCreateSessionFixture.ReleaseCreateTaskCompletionSource.TrySetResult();
      TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(2));

      testRunStats.Success.ShouldBeFalse();
      TestNodeInfo testNodeInfo = sessionFixtureCollectingSink.Results.Single(testNodeInfo => testNodeInfo.DisplayName == "OnlyTest");
      testNodeInfo.State.ShouldBe(TestNodeState.Error);
      testNodeInfo.Exception.ShouldBeOfType<InvalidOperationException>();
      testNodeInfo.Exception.Message.ShouldContain("ended while");
      BlockedCreateSessionFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      BlockedCreateSessionFixture.ReleaseCreateTaskCompletionSource.TrySetResult();
      await EndLeftoverSessionAsync();
      TestRunner.ClearRegisteredSessionFixtures();
      BlockedCreateSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task SessionOfOneDisposeFailure_Should_FailRunWithoutThrowing()
  {
    FailingDisposeSessionFixture.Reset();
    TestRunner.ClearRegisteredSessionFixtures();
    TestRunner.RegisterSessionFixture<FailingDisposeSessionFixture>();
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
      await EndLeftoverSessionAsync();
      TestRunner.ClearRegisteredSessionFixtures();
      FailingDisposeSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTests))]
  public static async Task SessionOfOneDisposeFailure_Should_ReturnExitCodeOne()
  {
    FailingDisposeSessionFixture.Reset();
    TestRunner.ClearRegisteredSessionFixtures();
    TestRunner.RegisterSessionFixture<FailingDisposeSessionFixture>();
    try
    {
      int exitCode = await TestRunner.RunTests<UsesFailingDisposeFixture>();
      exitCode.ShouldBe(1);
      FailingDisposeSessionFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      await EndLeftoverSessionAsync();
      TestRunner.ClearRegisteredSessionFixtures();
      FailingDisposeSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task SessionOfOneDisposeFailure_Should_KeepBodyException()
  {
    FailingDisposeSessionFixture.Reset();
    TestRunner.ClearRegisteredSessionFixtures();
    TestRunner.RegisterSessionFixture<FailingDisposeSessionFixture>();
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
      await EndLeftoverSessionAsync();
      TestRunner.ClearRegisteredSessionFixtures();
      FailingDisposeSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
  public static async Task SessionOfOneDisposeFailure_Should_NotMaskInFlightException()
  {
    FailingDisposeSessionFixture.Reset();
    TestRunner.ClearRegisteredSessionFixtures();
    TestRunner.RegisterSessionFixture<FailingDisposeSessionFixture>();
    try
    {
      InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(
        () => TestRunner.RunTestsAsync<UsesFailingDisposeFixture>(new SessionDisposeThrowingSink()));
      invalidOperationException.Message.ShouldContain("sink boom");
      FailingDisposeSessionFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      await EndLeftoverSessionAsync();
      TestRunner.ClearRegisteredSessionFixtures();
      FailingDisposeSessionFixture.Reset();
    }
  }

  [Proves(typeof(SessionFixture), nameof(SessionFixture.GetAsync))]
  public static async Task ConcurrentGet_Should_ShareOneInstance()
  {
    CountingSessionFixture.Reset();
    TestRunner.ClearRegisteredSessionFixtures();
    TestRunner.RegisterSessionFixture<CountingSessionFixture>();
    try
    {
      TestRunner.BeginTestSession();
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

      await TestRunner.EndTestSessionAsync();
      CountingSessionFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      await EndLeftoverSessionAsync();
      TestRunner.ClearRegisteredSessionFixtures();
      CountingSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
  public static async Task ConcurrentEndDuringCreate_Should_DisposeAndLeaveNoLiveInstance()
  {
    await ClearLiveSessionFixturesAsync();
    BlockedCreateSessionFixture.Reset();
    TestRunner.RegisterSessionFixture<BlockedCreateSessionFixture>();
    try
    {
      TestRunner.BeginTestSession();
      Task<BlockedCreateSessionFixture> getTask = SessionFixture.GetAsync<BlockedCreateSessionFixture>();
      await BlockedCreateSessionFixture.CreateStartedTaskCompletionSource.Task;

      Task endTask = TestRunner.EndTestSessionAsync();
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
      TestRunner.ClearRegisteredSessionFixtures();
    }
    finally
    {
      BlockedCreateSessionFixture.ReleaseCreateTaskCompletionSource.TrySetResult();
      await EndLeftoverSessionAsync();
      TestRunner.ClearRegisteredSessionFixtures();
      BlockedCreateSessionFixture.Reset();
    }
  }

  [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
  public static async Task ConcurrentBeginEnd_Should_ReturnNestingToZero()
  {
    await ClearLiveSessionFixturesAsync();
    CountingSessionFixture.Reset();
    TestRunner.RegisterSessionFixture<CountingSessionFixture>();
    try
    {
      await EndLeftoverSessionAsync();
      Task[] workers = new Task[8];
      for (int index = 0; index < workers.Length; index++)
      {
        workers[index] = Task.Run(async () =>
        {
          for (int step = 0; step < 20; step++)
          {
            TestRunner.BeginTestSession();
            await TestRunner.EndTestSessionAsync().ConfigureAwait(false);
          }
        });
      }

      await Task.WhenAll(workers);

      TestRunner.BeginTestSession();
      _ = await SessionFixture.GetAsync<CountingSessionFixture>();
      await TestRunner.EndTestSessionAsync();
      CountingSessionFixture.CreateCount.ShouldBe(1);
      CountingSessionFixture.DisposeCount.ShouldBe(1);
    }
    finally
    {
      await EndLeftoverSessionAsync();
      TestRunner.ClearRegisteredSessionFixtures();
      CountingSessionFixture.Reset();
    }
  }

  private static async Task EndLeftoverSessionAsync()
  {
    try
    {
      await TestRunner.EndTestSessionAsync();
    }
    catch (InvalidOperationException)
    {
    }
  }
}
