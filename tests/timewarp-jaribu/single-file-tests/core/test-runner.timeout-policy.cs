#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:include test-runner.timeout-policy.fixtures.cs

#region Purpose
// Proves timeout validation, timer disposal, late-fault tracing, and hook budgets.
#endregion

#region Design
// A recording TimeProvider stands in for the clock. Tests fire its timers,
// so the suite does not sleep for the configured budget. Fixtures are not
// registered. Only TimeoutPolicy_Given_ is a top-level test class.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  using System.Diagnostics;

  [TestTag("Jaribu")]
  public class TimeoutPolicy_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<TimeoutPolicy_Given_>();

    [Proves(typeof(TestRunner), nameof(TestRunner.DefaultHookTimeout))]
    public static async Task Attribute_Should_RejectNonPositiveMilliseconds()
    {
      Should.Throw<ArgumentOutOfRangeException>(() => new TimeoutAttribute(0));
      Should.Throw<ArgumentOutOfRangeException>(() => new TimeoutAttribute(-1));
      TimeoutAttribute timeoutAttribute = new(15);
      timeoutAttribute.Milliseconds.ShouldBe(15);
      Should.Throw<ArgumentOutOfRangeException>(() => TestRunner.DefaultHookTimeout = TimeSpan.Zero);
      Should.Throw<ArgumentOutOfRangeException>(
        () => TestRunner.DefaultHookTimeout = TimeSpan.FromMilliseconds(-1));
      Should.Throw<ArgumentOutOfRangeException>(
        () => TestRunner.DefaultHookTimeout = TimeSpan.FromTicks(1));
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task SynchronousBody_Should_TimeOutBeforeTheWait()
    {
      using ClockScope clockScope = new();
      TimeoutPolicyCollectingSink timeoutPolicyCollectingSink = new();
      await TestRunner.RunTestsAsync<SynchronousTimeoutFixture>(timeoutPolicyCollectingSink);

      TestNodeInfo testNodeInfo = timeoutPolicyCollectingSink.Results.Single();
      testNodeInfo.State.ShouldBe(TestNodeState.Timeout);
      testNodeInfo.Message.ShouldBe("Timeout after 10ms");
      clockScope.RecordingTimeProvider.TimerCount.ShouldBe(0);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Setup_Should_ArmOnlyTheRemainingBudget()
    {
      using ClockScope clockScope = new();
      TimeoutPolicyCollectingSink timeoutPolicyCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<PartialBudgetFixture>(timeoutPolicyCollectingSink);

      testRunStats.Success.ShouldBeTrue();
      clockScope.RecordingTimeProvider.LastDueTime.ShouldBe(TimeSpan.FromMilliseconds(6));
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task NullBodyTask_Should_ReportAnError()
    {
      TimeoutPolicyCollectingSink timeoutPolicyCollectingSink = new();
      await TestRunner.RunTestsAsync<NullTaskFixture>(timeoutPolicyCollectingSink);

      TestNodeInfo testNodeInfo = timeoutPolicyCollectingSink.Results.Single();
      testNodeInfo.State.ShouldBe(TestNodeState.Error);
      testNodeInfo.Exception.ShouldBeOfType<InvalidOperationException>();
      testNodeInfo.Exception.Message.ShouldContain("did not return Task");
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task FastBody_Should_DisposeTheTimer()
    {
      using ClockScope clockScope = new();
      TimeoutPolicyCollectingSink timeoutPolicyCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<FastTimeoutFixture>(timeoutPolicyCollectingSink);

      testRunStats.Success.ShouldBeTrue();
      clockScope.RecordingTimeProvider.TimerCount.ShouldBe(1);
      clockScope.RecordingTimeProvider.TimerAt(0).Disposed.ShouldBeTrue();
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task NoBudget_Should_NotCreateATimer()
    {
      using ClockScope clockScope = new();
      TimeoutPolicyCollectingSink timeoutPolicyCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<NoBudgetFixture>(timeoutPolicyCollectingSink);

      testRunStats.Success.ShouldBeTrue();
      clockScope.RecordingTimeProvider.TimerCount.ShouldBe(0);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task ThrownTimeoutException_Should_StayFailed()
    {
      TimeoutPolicyCollectingSink timeoutPolicyCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<ThrowsTimeoutFixture>(timeoutPolicyCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      TestNodeInfo testNodeInfo = timeoutPolicyCollectingSink.Results.Single();
      testNodeInfo.State.ShouldBe(TestNodeState.Failed);
      testNodeInfo.Exception.ShouldBeOfType<TimeoutException>();
      testNodeInfo.Exception.Message.ShouldBe("body timeout");
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task LateFault_Should_BeTraced()
    {
      LateFaultFixture.Reset();
      using ClockScope clockScope = new();
      LineListener lineListener = new();
      Trace.Listeners.Add(lineListener);
      try
      {
        TimeoutPolicyCollectingSink timeoutPolicyCollectingSink = new();
        Task<TestRunStats> run = TestRunner.RunTestsAsync<LateFaultFixture>(timeoutPolicyCollectingSink);
        await WaitForTimerAsync(clockScope.RecordingTimeProvider);
        clockScope.RecordingTimeProvider.FireAll();
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(2));

        testRunStats.Success.ShouldBeFalse();
        timeoutPolicyCollectingSink.Results.Single().State.ShouldBe(TestNodeState.Timeout);
        LateFaultFixture.TaskCompletionSource.TrySetResult();
        await WaitForTraceAsync(lineListener, "late boom");
      }
      finally
      {
        Trace.Listeners.Remove(lineListener);
        LateFaultFixture.TaskCompletionSource.TrySetResult();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Setup_Should_TimeoutBeforeTheBody()
    {
      SetupHangFixture.Reset();
      using ClockScope clockScope = new();
      try
      {
        TimeoutPolicyCollectingSink timeoutPolicyCollectingSink = new();
        Task<TestRunStats> run = TestRunner.RunTestsAsync<SetupHangFixture>(timeoutPolicyCollectingSink);
        await WaitForTimerAsync(clockScope.RecordingTimeProvider);
        clockScope.RecordingTimeProvider.TimerCount.ShouldBe(1);
        clockScope.RecordingTimeProvider.FireAll();
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(2));

        testRunStats.Success.ShouldBeFalse();
        TestNodeInfo testNodeInfo = timeoutPolicyCollectingSink.Results.Single();
        testNodeInfo.State.ShouldBe(TestNodeState.Timeout);
        testNodeInfo.Message.ShouldNotBeNull();
        testNodeInfo.Message.ShouldContain("Setup");
        SetupHangFixture.Body.ShouldBe(0);
        SetupHangFixture.CleanUpCount.ShouldBe(0);
        clockScope.RecordingTimeProvider.TimerAt(0).Disposed.ShouldBeTrue();
      }
      finally
      {
        SetupHangFixture.TaskCompletionSource.TrySetResult();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task DefaultHookTimeout_Should_TimeOutCleanUp()
    {
      CleanUpHangFixture.Reset();
      using ClockScope clockScope = new(TimeSpan.FromMinutes(1));
      try
      {
        TimeoutPolicyCollectingSink timeoutPolicyCollectingSink = new();
        Task<TestRunStats> run = TestRunner.RunTestsAsync<CleanUpHangFixture>(timeoutPolicyCollectingSink);
        await WaitForTimerAsync(clockScope.RecordingTimeProvider);
        clockScope.RecordingTimeProvider.FireAll();
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(2));

        testRunStats.Success.ShouldBeFalse();
        TestNodeInfo testNodeInfo = timeoutPolicyCollectingSink.Results.Single();
        testNodeInfo.State.ShouldBe(TestNodeState.Timeout);
        testNodeInfo.Exception.ShouldBeOfType<TimeoutException>();
        testNodeInfo.Message.ShouldNotBeNull();
        testNodeInfo.Message.ShouldContain("CleanUp");
        CleanUpHangFixture.Body.ShouldBe(1);
      }
      finally
      {
        CleanUpHangFixture.TaskCompletionSource.TrySetResult();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task SetupOnce_Should_TimeoutEveryCase()
    {
      SetupOnceHangFixture.Reset();
      using ClockScope clockScope = new();
      try
      {
        TimeoutPolicyCollectingSink timeoutPolicyCollectingSink = new();
        Task<TestRunStats> run = TestRunner.RunTestsAsync<SetupOnceHangFixture>(timeoutPolicyCollectingSink);
        await WaitForTimerAsync(clockScope.RecordingTimeProvider);
        clockScope.RecordingTimeProvider.FireAll();
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(2));

        testRunStats.Success.ShouldBeFalse();
        testRunStats.FailedCount.ShouldBe(2);
        timeoutPolicyCollectingSink.Results.Count.ShouldBe(2);
        timeoutPolicyCollectingSink.Results.ShouldAllBe(testNodeInfo => testNodeInfo.State == TestNodeState.Timeout);
        SetupOnceHangFixture.Body.ShouldBe(0);
      }
      finally
      {
        SetupOnceHangFixture.TaskCompletionSource.TrySetResult();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task CleanUpOnce_Should_EmitTimeoutNode()
    {
      CleanUpOnceHangFixture.Reset();
      using ClockScope clockScope = new();
      try
      {
        TimeoutPolicyCollectingSink timeoutPolicyCollectingSink = new();
        Task<TestRunStats> run = TestRunner.RunTestsAsync<CleanUpOnceHangFixture>(timeoutPolicyCollectingSink);
        await WaitForEnteredTimerAsync(clockScope.RecordingTimeProvider, () => CleanUpOnceHangFixture.Entered > 0);
        clockScope.RecordingTimeProvider.FireAll();
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(2));

        testRunStats.Success.ShouldBeFalse();
        timeoutPolicyCollectingSink.Results.Single(testNodeInfo => testNodeInfo.DisplayName == "Only").State.ShouldBe(TestNodeState.Passed);
        TestNodeInfo testNodeInfo = timeoutPolicyCollectingSink.Results.Single(testNodeInfo => testNodeInfo.DisplayName == "CleanUpOnce");
        testNodeInfo.State.ShouldBe(TestNodeState.Timeout);
        testNodeInfo.Exception.ShouldBeOfType<TimeoutException>();
      }
      finally
      {
        CleanUpOnceHangFixture.TaskCompletionSource.TrySetResult();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task AlreadyFaultedAtFire_Should_ReportTheStoredFault()
    {
      FaultAtFireFixture.Reset();
      using ClockScope clockScope = new();
      try
      {
        TimeoutPolicyCollectingSink timeoutPolicyCollectingSink = new();
        Task<TestRunStats> run = TestRunner.RunTestsAsync<FaultAtFireFixture>(timeoutPolicyCollectingSink);
        await WaitForTimerAsync(clockScope.RecordingTimeProvider);
        clockScope.RecordingTimeProvider.TimerAt(0).BeforeFire = static () =>
          FaultAtFireFixture.TaskCompletionSource.TrySetException(new InvalidOperationException("stored fault"));
        clockScope.RecordingTimeProvider.FireAll();
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(2));

        testRunStats.Success.ShouldBeFalse();
        TestNodeInfo testNodeInfo = timeoutPolicyCollectingSink.Results.Single();
        testNodeInfo.State.ShouldBe(TestNodeState.Failed);
        testNodeInfo.Exception.ShouldBeOfType<InvalidOperationException>();
        testNodeInfo.Exception.Message.ShouldBe("stored fault");
      }
      finally
      {
        FaultAtFireFixture.TaskCompletionSource.TrySetResult();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task CreateTimeout_Should_LetTheNextClassRetry()
    {
      RetryAfterTimeoutFixture.Reset();
      TestRunner.ClearRegisteredSessionFixtures();
      TestRunner.RegisterSessionFixture<RetryAfterTimeoutFixture>();
      using ClockScope clockScope = new();
      try
      {
        TestRunner.BeginTestSession();
        TimeoutPolicyCollectingSink timeoutPolicyCollectingSink = new();
        Task<TestRunStats> firstRun = TestRunner.RunTestsAsync<TimesOutCreateFixture>(timeoutPolicyCollectingSink);
        await WaitForTimerAsync(clockScope.RecordingTimeProvider);
        clockScope.RecordingTimeProvider.FireAll();
        TestRunStats firstTestRunStats = await firstRun.WaitAsync(TimeSpan.FromSeconds(2));
        TestRunStats secondTestRunStats = await TestRunner.RunTestsAsync<RetriesCreateFixture>(timeoutPolicyCollectingSink);

        firstTestRunStats.Success.ShouldBeFalse();
        timeoutPolicyCollectingSink.Results.Single(testNodeInfo => testNodeInfo.DisplayName == "First").State.ShouldBe(TestNodeState.Timeout);
        secondTestRunStats.Success.ShouldBeTrue();
        timeoutPolicyCollectingSink.Results.Single(testNodeInfo => testNodeInfo.DisplayName == "Second").State.ShouldBe(TestNodeState.Passed);
        RetryAfterTimeoutFixture.Started.ShouldBe(2);
      }
      finally
      {
        RetryAfterTimeoutFixture.TaskCompletionSource.TrySetResult();
        try
        {
          await TestRunner.EndTestSessionAsync();
        }
        catch (InvalidOperationException)
        {
        }

        TestRunner.ClearRegisteredSessionFixtures();
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task CreateAsync_Should_TimeoutAndDisposeTheLateInstance()
    {
      CreateHangFixture.Reset();
      TestRunner.ClearRegisteredSessionFixtures();
      TestRunner.RegisterSessionFixture<CreateHangFixture>();
      using ClockScope clockScope = new();
      try
      {
        TimeoutPolicyCollectingSink timeoutPolicyCollectingSink = new();
        Task<TestRunStats> run = TestRunner.RunTestsAsync<UsesCreateHangFixture>(timeoutPolicyCollectingSink);
        await WaitForTimerAsync(clockScope.RecordingTimeProvider);
        clockScope.RecordingTimeProvider.FireAll();
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(2));

        testRunStats.Success.ShouldBeFalse();
        TestNodeInfo testNodeInfo = timeoutPolicyCollectingSink.Results.Single(testNodeInfo => testNodeInfo.DisplayName == "Only");
        testNodeInfo.State.ShouldBe(TestNodeState.Timeout);
        testNodeInfo.Exception.ShouldBeOfType<TimeoutException>();
        testNodeInfo.Message.ShouldNotBeNull();
        testNodeInfo.Message.ShouldContain("CreateAsync");
        CreateHangFixture.GateTaskCompletionSource.TrySetResult();
        await CreateHangFixture.DisposedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(2));
      }
      finally
      {
        CreateHangFixture.GateTaskCompletionSource.TrySetResult();
        try
        {
          await TestRunner.EndTestSessionAsync();
        }
        catch (InvalidOperationException)
        {
        }

        TestRunner.ClearRegisteredSessionFixtures();
      }
    }

    private static async Task WaitForTimerAsync(RecordingTimeProvider recordingTimeProvider)
      => await WaitForEnteredTimerAsync(recordingTimeProvider, static () => true);

    private static async Task WaitForEnteredTimerAsync(
      RecordingTimeProvider recordingTimeProvider,
      Func<bool> entered)
    {
      DateTimeOffset deadline = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(2);
      while (!entered() || !recordingTimeProvider.HasLiveTimer())
      {
        if (DateTimeOffset.UtcNow > deadline)
        {
          throw new TimeoutException("The runner did not create a timeout timer.");
        }

        await Task.Delay(10);
      }
    }

    private static async Task WaitForTraceAsync(LineListener lineListener, string text)
    {
      DateTimeOffset deadline = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(2);
      while (!lineListener.Text.Contains(text, StringComparison.Ordinal))
      {
        if (DateTimeOffset.UtcNow > deadline)
        {
          throw new TimeoutException($"Trace did not contain '{text}'.");
        }

        await Task.Delay(10);
      }
    }
  }

}
