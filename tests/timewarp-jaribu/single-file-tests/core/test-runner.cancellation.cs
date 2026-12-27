#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:include test-runner.cancellation.fixtures.cs

#region Purpose
// Proves a caller token cancels the in-flight test, skips the rest, and fails the run.
#endregion

#region Design
// Fixtures block on a TaskCompletionSource instead of a long delay. The meta-test
// releases that source after the assertions so a missed cancel fails in five seconds
// and the abandoned task still completes. Fixtures are not ModuleInitializer-registered.
// Scenario fixtures live in a sibling file so each file stays within the line cap.
// A single-file run includes that sibling. One fixture throws from CleanUpOnce
// before it returns a task, after the body has cancelled the run.

// A broken end can leave host depth nested once per in-flight begin.
// A broken EndTestSessionAsync leaves the instance live and the host depth nested.
// Dispose can throw after the instance is dropped; the next clear then succeeds.
// The instance is already dropped. The next clear finishes the reset.
// Dispose did not finish. The session end below still runs when it is open.
// The cancelled end already closed the host session.
// The abandoned bodies finish after release. Wait for them so a late increment
// cannot land after the next test resets the shared counters.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  using System.Reflection;

  [TestTag("Jaribu")]
  public class Cancellation_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Cancellation_Given_>();

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task MidRun_Should_CancelTheCurrentTestAndSkipTheRest()
    {
      CancellationCollectingSink cancellationCollectingSink = new();
      (CancellationTokenSource cancellationTokenSource, TaskCompletionSource taskCompletionSource) = Hold.Reset();
      try
      {
        Task<TestRunStats> run = TestRunner.RunTestsAsync<HoldPairFixture>(
          cancellationCollectingSink,
          cancellationToken: cancellationTokenSource.Token);
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(5));

        testRunStats.Success.ShouldBeFalse();
        testRunStats.FailedCount.ShouldBe(1);
        HoldPairFixture.Entered.ShouldBe(1);
        HoldPairFixture.Finished.ShouldBe(0);
        TestNodeInfo testNodeInfo = cancellationCollectingSink.Results.Single();
        testNodeInfo.State.ShouldBe(TestNodeState.Cancelled);
        testNodeInfo.Exception.ShouldBeOfType<OperationCanceledException>();
        testNodeInfo.Message.ShouldBe("Cancelled");
      }
      finally
      {
        taskCompletionSource.TrySetResult();
        await Hold.DrainAsync();
        cancellationTokenSource.Dispose();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTests))]
    public static async Task MidRun_Should_ExitNonZero()
    {
      (CancellationTokenSource cancellationTokenSource, TaskCompletionSource taskCompletionSource) = Hold.Reset();
      try
      {
        Task<int> run = TestRunner.RunTests<HoldPairFixture>(cancellationToken: cancellationTokenSource.Token);
        int exitCode = await run.WaitAsync(TimeSpan.FromSeconds(5));
        exitCode.ShouldBe(1);
        HoldPairFixture.Entered.ShouldBe(1);
        HoldPairFixture.Finished.ShouldBe(0);
      }
      finally
      {
        taskCompletionSource.TrySetResult();
        await Hold.DrainAsync();
        cancellationTokenSource.Dispose();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTests))]
    public static async Task AlreadyCancelled_Should_StartNothingAndExitNonZero()
    {
      using CancellationTokenSource cancellationTokenSource = new();
      cancellationTokenSource.Cancel();
      QuickFixture.Entered = 0;

      int exitCode = await TestRunner.RunTests<QuickFixture>(cancellationToken: cancellationTokenSource.Token);

      exitCode.ShouldBe(1);
      QuickFixture.Entered.ShouldBe(0);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Timeout_Should_StayTimeoutWhenTheTokenIsNotCancelled()
    {
      CancellationCollectingSink cancellationCollectingSink = new();
      TaskCompletionSource taskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      TimeoutHoldFixture.TaskCompletionSource = taskCompletionSource;
      try
      {
        Task<TestRunStats> run = TestRunner.RunTestsAsync<TimeoutHoldFixture>(cancellationCollectingSink);
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(5));

        testRunStats.Success.ShouldBeFalse();
        cancellationCollectingSink.Results.Single().State.ShouldBe(TestNodeState.Timeout);
      }
      finally
      {
        taskCompletionSource.TrySetResult();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Cancel_Should_WinOverTimeout()
    {
      CancellationCollectingSink cancellationCollectingSink = new();
      (CancellationTokenSource cancellationTokenSource, TaskCompletionSource taskCompletionSource) = Hold.Reset();
      CancelBeatsTimeoutFixture.CancellationTokenSource = cancellationTokenSource;
      CancelBeatsTimeoutFixture.TaskCompletionSource = taskCompletionSource;
      CancelBeatsTimeoutFixture.Entered = 0;
      try
      {
        Task<TestRunStats> run = TestRunner.RunTestsAsync<CancelBeatsTimeoutFixture>(
          cancellationCollectingSink,
          cancellationToken: cancellationTokenSource.Token);
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(5));

        testRunStats.Success.ShouldBeFalse();
        cancellationCollectingSink.Results.Single().State.ShouldBe(TestNodeState.Cancelled);
        CancelBeatsTimeoutFixture.Entered.ShouldBe(1);
      }
      finally
      {
        taskCompletionSource.TrySetResult();
        cancellationTokenSource.Dispose();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Setup_Should_StopBeforeTheBody()
    {
      CancellationCollectingSink cancellationCollectingSink = new();
      (CancellationTokenSource cancellationTokenSource, TaskCompletionSource taskCompletionSource) = Hold.Reset();
      SetupHoldFixture.Bind(cancellationTokenSource, taskCompletionSource);
      try
      {
        Task<TestRunStats> run = TestRunner.RunTestsAsync<SetupHoldFixture>(
          cancellationCollectingSink,
          cancellationToken: cancellationTokenSource.Token);
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(5));

        testRunStats.Success.ShouldBeFalse();
        cancellationCollectingSink.Results.Single().State.ShouldBe(TestNodeState.Cancelled);
        SetupHoldFixture.Body.ShouldBe(0);
        SetupHoldFixture.SetupFinished.ShouldBe(0);
        SetupHoldFixture.CleanUpEntered.ShouldBe(0);
      }
      finally
      {
        taskCompletionSource.TrySetResult();
        cancellationTokenSource.Dispose();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task SetupOnce_Should_SkipBodiesAndStillCleanUpOnce()
    {
      CancellationCollectingSink cancellationCollectingSink = new();
      (CancellationTokenSource cancellationTokenSource, TaskCompletionSource taskCompletionSource) = Hold.Reset();
      SetupOnceHoldFixture.Bind(cancellationTokenSource, taskCompletionSource);
      try
      {
        Task<TestRunStats> run = TestRunner.RunTestsAsync<SetupOnceHoldFixture>(
          cancellationCollectingSink,
          cancellationToken: cancellationTokenSource.Token);
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(5));

        testRunStats.Success.ShouldBeFalse();
        testRunStats.FailedCount.ShouldBe(1);
        cancellationCollectingSink.Results.Single().State.ShouldBe(TestNodeState.Cancelled);
        SetupOnceHoldFixture.Body.ShouldBe(0);
        SetupOnceHoldFixture.CleanUpOnceEntered.ShouldBe(1);
      }
      finally
      {
        taskCompletionSource.TrySetResult();
        cancellationTokenSource.Dispose();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    [Input(false)]
    [Input(true)]
    public static async Task CleanUp_Should_CancelAPassingOrSkippedBody(bool skip)
    {
      CancellationCollectingSink cancellationCollectingSink = new();
      (CancellationTokenSource cancellationTokenSource, TaskCompletionSource taskCompletionSource) = Hold.Reset();
      CleanUpHoldFixture.Bind(cancellationTokenSource, taskCompletionSource, skip);
      try
      {
        Task<TestRunStats> run = TestRunner.RunTestsAsync<CleanUpHoldFixture>(
          cancellationCollectingSink,
          cancellationToken: cancellationTokenSource.Token);
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(5));

        testRunStats.Success.ShouldBeFalse();
        cancellationCollectingSink.Results.Single().State.ShouldBe(TestNodeState.Cancelled);
        CleanUpHoldFixture.Body.ShouldBe(1);
        testRunStats.FailedCount.ShouldBe(1);
        testRunStats.SkippedCount.ShouldBe(0);
        taskCompletionSource.Task.IsCompleted.ShouldBeFalse();
      }
      finally
      {
        taskCompletionSource.TrySetResult();
        cancellationTokenSource.Dispose();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTests))]
    public static async Task CleanUpOnce_Should_ReturnOneWhenItThrowsBeforeATaskAfterCancel()
    {
      using CancellationTokenSource cancellationTokenSource = new();
      SyncThrowCleanUpOnceFixture.Bind(cancellationTokenSource);

      Task<int> run = TestRunner.RunTests<SyncThrowCleanUpOnceFixture>(cancellationToken: cancellationTokenSource.Token);
      int exitCode = await run.WaitAsync(TimeSpan.FromSeconds(5));

      exitCode.ShouldBe(1);
      SyncThrowCleanUpOnceFixture.Body.ShouldBe(1);
      SyncThrowCleanUpOnceFixture.CleanUpOnceEntered.ShouldBe(1);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunAllTests))]
    public static async Task RunAllTests_Should_NotStartTheNextClass()
    {
      Type[] saved = [.. TestRunner.RegisteredTestClasses];
      (CancellationTokenSource cancellationTokenSource, TaskCompletionSource taskCompletionSource) = Hold.Reset();
      LaterClassFixture.Entered = 0;
      try
      {
        TestRunner.ClearRegisteredTests();
        TestRunner.RegisterTests<HoldPairFixture>();
        TestRunner.RegisterTests<LaterClassFixture>();

        Task<int> run = TestRunner.RunAllTests(cancellationToken: cancellationTokenSource.Token);
        int exitCode = await run.WaitAsync(TimeSpan.FromSeconds(5));

        exitCode.ShouldBe(1);
        HoldPairFixture.Entered.ShouldBe(1);
        HoldPairFixture.Finished.ShouldBe(0);
        LaterClassFixture.Entered.ShouldBe(0);
      }
      finally
      {
        taskCompletionSource.TrySetResult();
        await Hold.DrainAsync();
        cancellationTokenSource.Dispose();
        TestRunner.ClearRegisteredTests();
        MethodInfo methodInfo = typeof(TestRunner).GetMethod(nameof(TestRunner.RegisterTests))!;
        foreach (Type type in saved)
        {
          methodInfo.MakeGenericMethod(type).Invoke(null, null);
        }
      }
    }

    [Proves(typeof(SessionFixture), nameof(SessionFixture.GetAsync))]
    public static async Task CreateAsync_Should_StopWhenTheTokenFires()
    {
      TestRunner.ClearRegisteredSessionFixtures();
      TestRunner.RegisterSessionFixture<SlowCreateFixture>();
      using CancellationTokenSource cancellationTokenSource = new();
      TaskCompletionSource startedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      TaskCompletionSource releaseTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      SlowCreateFixture.Reset(startedTaskCompletionSource, releaseTaskCompletionSource);
      TestRunner.BeginTestSession();
      try
      {
        Task<SlowCreateFixture> get = SessionFixture.GetAsync<SlowCreateFixture>(cancellationTokenSource.Token);
        await startedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cancellationTokenSource.Cancel();
        await Should.ThrowAsync<OperationCanceledException>(async () => await get);
        SlowCreateFixture.Finished.ShouldBe(0);
        SlowCreateFixture.Entered.ShouldBe(1);
      }
      finally
      {
        releaseTaskCompletionSource.TrySetResult();
        await TestRunner.EndTestSessionAsync();
        TestRunner.ClearRegisteredSessionFixtures();
      }
    }

    private static async Task ClearLiveSessionFixturesAsync()
    {
      for (int attempt = 0; attempt < 512; attempt++)
      {
        try
        {
          TestRunner.ClearRegisteredSessionFixtures();
          return;
        }
        catch (InvalidOperationException invalidOperationException) when (invalidOperationException.Message.Contains(
          "live instance",
          StringComparison.Ordinal))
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

      TestRunner.ClearRegisteredSessionFixtures();
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
    public static async Task DisposeAsync_Should_StopWhenTheTokenFires()
    {
      await ClearLiveSessionFixturesAsync();
      TestRunner.RegisterSessionFixture<SlowDisposeFixture>();
      using CancellationTokenSource cancellationTokenSource = new();
      TaskCompletionSource startedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      TaskCompletionSource releaseTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      SlowDisposeFixture.Reset(startedTaskCompletionSource, releaseTaskCompletionSource);
      TestRunner.BeginTestSession();
      try
      {
        await SessionFixture.GetAsync<SlowDisposeFixture>();
        Task end = TestRunner.EndTestSessionAsync(cancellationTokenSource.Token);
        await startedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cancellationTokenSource.Cancel();
        await Should.ThrowAsync<OperationCanceledException>(async () => await end);
        SlowDisposeFixture.Finished.ShouldBe(0);
        SlowDisposeFixture.Entered.ShouldBe(1);
      }
      finally
      {
        releaseTaskCompletionSource.TrySetResult();
        TestRunner.ClearRegisteredSessionFixtures();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
    public static async Task EndSession_Should_StartDisposeOnEveryFixtureWhenAlreadyCancelled()
    {
      await ClearLiveSessionFixturesAsync();
      TestRunner.RegisterSessionFixture<FirstCancelledDisposeFixture>();
      TestRunner.RegisterSessionFixture<SecondCancelledDisposeFixture>();
      using CancellationTokenSource cancellationTokenSource = new();
      cancellationTokenSource.Cancel();
      TaskCompletionSource firstReleaseTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      TaskCompletionSource secondReleaseTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      TaskCompletionSource firstFinishedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      TaskCompletionSource secondFinishedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      FirstCancelledDisposeFixture.Reset(firstReleaseTaskCompletionSource, firstFinishedTaskCompletionSource);
      SecondCancelledDisposeFixture.Reset(secondReleaseTaskCompletionSource, secondFinishedTaskCompletionSource);
      TestRunner.BeginTestSession();
      try
      {
        await SessionFixture.GetAsync<FirstCancelledDisposeFixture>();
        await SessionFixture.GetAsync<SecondCancelledDisposeFixture>();
        await Should.ThrowAsync<OperationCanceledException>(
          async () => await TestRunner.EndTestSessionAsync(cancellationTokenSource.Token));
        FirstCancelledDisposeFixture.Entered.ShouldBe(1);
        SecondCancelledDisposeFixture.Entered.ShouldBe(1);
      }
      finally
      {
        firstReleaseTaskCompletionSource.TrySetResult();
        secondReleaseTaskCompletionSource.TrySetResult();
        try
        {
          await Task.WhenAll(firstFinishedTaskCompletionSource.Task, secondFinishedTaskCompletionSource.Task)
            .WaitAsync(TimeSpan.FromSeconds(5));
        }
        catch (TimeoutException)
        {
        }

        try
        {
          await TestRunner.EndTestSessionAsync();
        }
        catch (InvalidOperationException invalidOperationException) when (invalidOperationException.Message.Contains(
          "no active host session",
          StringComparison.Ordinal))
        {
        }

        TestRunner.ClearRegisteredSessionFixtures();
      }
    }
  }

  file sealed class CancellationCollectingSink : ITestResultSink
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

  file static class Hold
  {
    public static async Task DrainAsync()
    {
      DateTime deadline = DateTime.UtcNow.AddSeconds(5);
      while (Volatile.Read(ref HoldPairFixture.Finished) < Volatile.Read(ref HoldPairFixture.Entered)
        && DateTime.UtcNow < deadline)
      {
        await Task.Delay(10);
      }
    }

    public static (CancellationTokenSource Cts, TaskCompletionSource Release) Reset()
    {
      CancellationTokenSource cancellationTokenSource = new();
      TaskCompletionSource taskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      HoldPairFixture.CancellationTokenSource = cancellationTokenSource;
      HoldPairFixture.TaskCompletionSource = taskCompletionSource;
      HoldPairFixture.Entered = 0;
      HoldPairFixture.Finished = 0;
      return (cancellationTokenSource, taskCompletionSource);
    }
  }
}
