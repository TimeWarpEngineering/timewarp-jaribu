#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:include ../test-runner.helpers.cs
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

// The abandoned bodies finish after release. Wait for them so a late increment
// cannot land after the next test resets the shared counters.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  using System.Diagnostics;

  [TestTag("Jaribu")]
  public class Cancellation_Given_
  {
    [ModuleInitializer]
    internal static void Register()
    {
      RegisterTests<Cancellation_Given_>();
      RegisterSessionFixture<SlowCreateFixture>();
      RegisterSessionFixture<SlowDisposeFixture>();
      RegisterSessionFixture<FaultBeforeCancellationFixture>();
      RegisterSessionFixture<FirstCancelledDisposeFixture>();
      RegisterSessionFixture<SecondCancelledDisposeFixture>();
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task MidRun_Should_CancelTheCurrentTestAndSkipTheRest()
    {
      RunnerCollectingSink runnerCollectingSink = new();
      (CancellationTokenSource cancellationTokenSource, TaskCompletionSource taskCompletionSource) = Hold.Reset();
      try
      {
        Task<TestRunStats> run = TestRunner.RunTestsAsync<HoldPairFixture>(
          runnerCollectingSink,
          cancellationToken: cancellationTokenSource.Token);
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(5));

        testRunStats.Success.ShouldBeFalse();
        testRunStats.FailedCount.ShouldBe(1);
        HoldPairFixture.Entered.ShouldBe(1);
        HoldPairFixture.Finished.ShouldBe(0);
        TestNodeInfo testNodeInfo = runnerCollectingSink.Results.Single();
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
      RunnerCollectingSink runnerCollectingSink = new();
      TaskCompletionSource taskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      TimeoutHoldFixture.TaskCompletionSource = taskCompletionSource;
      try
      {
        Task<TestRunStats> run = TestRunner.RunTestsAsync<TimeoutHoldFixture>(runnerCollectingSink);
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(5));

        testRunStats.Success.ShouldBeFalse();
        runnerCollectingSink.Results.Single().State.ShouldBe(TestNodeState.Timeout);
      }
      finally
      {
        taskCompletionSource.TrySetResult();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Cancel_Should_WinOverTimeout()
    {
      RunnerCollectingSink runnerCollectingSink = new();
      (CancellationTokenSource cancellationTokenSource, TaskCompletionSource taskCompletionSource) = Hold.Reset();
      CancelBeatsTimeoutFixture.CancellationTokenSource = cancellationTokenSource;
      CancelBeatsTimeoutFixture.TaskCompletionSource = taskCompletionSource;
      CancelBeatsTimeoutFixture.Entered = 0;
      try
      {
        Task<TestRunStats> run = TestRunner.RunTestsAsync<CancelBeatsTimeoutFixture>(
          runnerCollectingSink,
          cancellationToken: cancellationTokenSource.Token);
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(5));

        testRunStats.Success.ShouldBeFalse();
        runnerCollectingSink.Results.Single().State.ShouldBe(TestNodeState.Cancelled);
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
      RunnerCollectingSink runnerCollectingSink = new();
      (CancellationTokenSource cancellationTokenSource, TaskCompletionSource taskCompletionSource) = Hold.Reset();
      SetupHoldFixture.Bind(cancellationTokenSource, taskCompletionSource);
      try
      {
        Task<TestRunStats> run = TestRunner.RunTestsAsync<SetupHoldFixture>(
          runnerCollectingSink,
          cancellationToken: cancellationTokenSource.Token);
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(5));

        testRunStats.Success.ShouldBeFalse();
        runnerCollectingSink.Results.Single().State.ShouldBe(TestNodeState.Cancelled);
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
    public static async Task SetupOnce_Should_CancelBothRowsOfFirstMethodAndCleanUpOnce()
    {
      RunnerCollectingSink runnerCollectingSink = new();
      (CancellationTokenSource cancellationTokenSource, TaskCompletionSource taskCompletionSource) = Hold.Reset();
      SetupOnceHoldFixture.Bind(cancellationTokenSource, taskCompletionSource);
      try
      {
        Task<TestRunStats> run = TestRunner.RunTestsAsync<SetupOnceHoldFixture>(
          runnerCollectingSink,
          cancellationToken: cancellationTokenSource.Token);
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(5));
        testRunStats.Success.ShouldBeFalse();
        testRunStats.FailedCount.ShouldBe(2);
        List<ReportedTestCase> discovered = [.. TestRunner.DiscoverTestCases(typeof(SetupOnceHoldFixture))];
        discovered.Count.ShouldBe(4);
        runnerCollectingSink.Results.Select(testNodeInfo => testNodeInfo.Uid)
          .ShouldBe(discovered.Take(2).Select(reportedTestCase => reportedTestCase.Uid));
        runnerCollectingSink.Results.ShouldAllBe(testNodeInfo => testNodeInfo.State == TestNodeState.Cancelled);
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
      RunnerCollectingSink runnerCollectingSink = new();
      (CancellationTokenSource cancellationTokenSource, TaskCompletionSource taskCompletionSource) = Hold.Reset();
      CleanUpHoldFixture.Bind(cancellationTokenSource, taskCompletionSource, skip);
      try
      {
        Task<TestRunStats> run = TestRunner.RunTestsAsync<CleanUpHoldFixture>(
          runnerCollectingSink,
          cancellationToken: cancellationTokenSource.Token);
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(5));

        testRunStats.Success.ShouldBeFalse();
        runnerCollectingSink.Results.Single().State.ShouldBe(TestNodeState.Cancelled);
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
      (CancellationTokenSource cancellationTokenSource, TaskCompletionSource taskCompletionSource) = Hold.Reset();
      LaterClassFixture.Entered = 0;
      await RunnerTestHelper.WithIsolatedRegistryAsync(async () =>
      {
        try
        {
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
        }
      });
    }

    [Proves(typeof(SessionFixture), nameof(SessionFixture.GetAsync))]
    public static async Task CreateAsync_Should_StopWhenTheTokenFires()
    {
      using CancellationTokenSource cancellationTokenSource = new();
      TaskCompletionSource startedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      TaskCompletionSource releaseTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      SlowCreateFixture.Reset(startedTaskCompletionSource, releaseTaskCompletionSource);
      await using TestSession testSession = TestRunner.BeginTestSession();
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
        await TestRunner.EndTestSessionAsync(testSession);
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
    public static async Task DisposeAsync_Should_TraceEarlierFailureAndStopWhenTheTokenFires()
    {
      using CancellationTokenSource cancellationTokenSource = new();
      TaskCompletionSource startedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      TaskCompletionSource releaseTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      SlowDisposeFixture.Reset(startedTaskCompletionSource, releaseTaskCompletionSource);
      using StringWriter stringWriter = new(System.Globalization.CultureInfo.InvariantCulture);
      using TextWriterTraceListener textWriterTraceListener = new(stringWriter);
      Trace.Listeners.Add(textWriterTraceListener);
      await using TestSession testSession = TestRunner.BeginTestSession();
      try
      {
        await SessionFixture.GetAsync<SlowDisposeFixture>();
        await SessionFixture.GetAsync<FaultBeforeCancellationFixture>();
        Task end = TestRunner.EndTestSessionAsync(testSession, cancellationTokenSource.Token);
        await startedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cancellationTokenSource.Cancel();
        await Should.ThrowAsync<OperationCanceledException>(async () => await end);
        SlowDisposeFixture.Finished.ShouldBe(0);
        SlowDisposeFixture.Entered.ShouldBe(1);
        stringWriter.ToString().ShouldContain("dispose before cancellation");
      }
      finally
      {
        Trace.Listeners.Remove(textWriterTraceListener);
        releaseTaskCompletionSource.TrySetResult();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.EndTestSessionAsync))]
    [Input(true)]
    [Input(false)]
    public static async Task EndSession_Should_StartDisposeOnEveryFixtureWhenCancelled(bool alreadyCancelled)
    {
      using CancellationTokenSource cancellationTokenSource = new();
      if (alreadyCancelled)
      {
        cancellationTokenSource.Cancel();
      }

      TaskCompletionSource firstReleaseTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      TaskCompletionSource secondReleaseTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      TaskCompletionSource firstFinishedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      TaskCompletionSource secondFinishedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      FirstCancelledDisposeFixture.Reset(firstReleaseTaskCompletionSource, firstFinishedTaskCompletionSource);
      SecondCancelledDisposeFixture.Reset(secondReleaseTaskCompletionSource, secondFinishedTaskCompletionSource);
      await using TestSession testSession = TestRunner.BeginTestSession();
      try
      {
        await SessionFixture.GetAsync<FirstCancelledDisposeFixture>();
        await SessionFixture.GetAsync<SecondCancelledDisposeFixture>();
        Task end = TestRunner.EndTestSessionAsync(testSession, cancellationTokenSource.Token);
        if (!alreadyCancelled)
        {
          SecondCancelledDisposeFixture.Entered.ShouldBe(1);
          FirstCancelledDisposeFixture.Entered.ShouldBe(0);
          cancellationTokenSource.Cancel();
        }

        await Should.ThrowAsync<OperationCanceledException>(async () => await end.WaitAsync(TimeSpan.FromSeconds(5)));
        FirstCancelledDisposeFixture.Entered.ShouldBe(1);
        SecondCancelledDisposeFixture.Entered.ShouldBe(1);
      }
      finally
      {
        firstReleaseTaskCompletionSource.TrySetResult();
        secondReleaseTaskCompletionSource.TrySetResult();
        await Task.WhenAll(firstFinishedTaskCompletionSource.Task, secondFinishedTaskCompletionSource.Task)
          .WaitAsync(TimeSpan.FromSeconds(5));
      }
    }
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
