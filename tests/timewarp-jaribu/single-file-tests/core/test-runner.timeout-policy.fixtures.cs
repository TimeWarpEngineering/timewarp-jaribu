#region Purpose
// Fixtures and the manual clock for timeout-policy tests. These classes are not registered.
#endregion

#region Design
// The recording provider stores timers instead of waiting on the system clock.
// The meta-test fires them. A class or DefaultHookTimeout is what creates a hook timer.
// RecordingTimer.Fire tolerates ObjectDisposedException when the wait has
// already observed a fault and disposed the source during the callback race.
#endregion

namespace TestRunner_;

sealed class TimeoutPolicyCollectingSink : ITestResultSink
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

sealed class ClockScope : IDisposable
{
  private readonly TimeProvider TimeProvider;
  private readonly TimeSpan? PreviousTimeout;

  public ClockScope(TimeSpan? hookTimeout = null)
  {
    TimeProvider = TestRunner.TimeProvider;
    PreviousTimeout = TestRunner.DefaultHookTimeout;
    RecordingTimeProvider = new RecordingTimeProvider();
    TestRunner.TimeProvider = RecordingTimeProvider;
    TestRunner.DefaultHookTimeout = hookTimeout;
  }

  public RecordingTimeProvider RecordingTimeProvider { get; }

  public void Dispose()
  {
    TestRunner.TimeProvider = TimeProvider;
    TestRunner.DefaultHookTimeout = PreviousTimeout;
  }
}

sealed class RecordingTimeProvider : TimeProvider
{
  private readonly Lock Lock = new();
  private readonly List<RecordingTimer> StoredTimers = [];

  private long Timestamp;

  public override long TimestampFrequency => TimeSpan.TicksPerSecond;
  public override long GetTimestamp() => Interlocked.Read(ref Timestamp);
  public void Advance(TimeSpan elapsed) => Interlocked.Add(ref Timestamp, elapsed.Ticks);
  public TimeSpan LastDueTime { get; private set; }

  public int TimerCount
  {
    get
    {
      lock (Lock)
      {
        return StoredTimers.Count;
      }
    }
  }

  public RecordingTimer TimerAt(int index)
  {
    lock (Lock)
    {
      return StoredTimers[index];
    }
  }

  public bool HasLiveTimer()
  {
    lock (Lock)
    {
      return StoredTimers.Exists(static recordingTimer => !recordingTimer.Disposed);
    }
  }

  public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
  {
    RecordingTimer recordingTimer = new(callback, state);
    lock (Lock)
    {
      LastDueTime = dueTime;
      StoredTimers.Add(recordingTimer);
    }

    return recordingTimer;
  }

  public void FireAll()
  {
    RecordingTimer[] snapshot;
    lock (Lock)
    {
      snapshot = [.. StoredTimers];
    }

    foreach (RecordingTimer recordingTimer in snapshot)
    {
      recordingTimer.Fire();
    }
  }
}

sealed class RecordingTimer : ITimer
{
  private readonly Lock Lock = new();
  private readonly TimerCallback TimerCallback;
  private readonly object? State;
  private bool IsDisposed;

  public RecordingTimer(TimerCallback timerCallback, object? state)
  {
    TimerCallback = timerCallback;
    State = state;
  }

  public Action? BeforeFire { get; set; }

  public bool Disposed
  {
    get
    {
      lock (Lock)
      {
        return IsDisposed;
      }
    }
  }

  public void Fire()
  {
    lock (Lock)
    {
      if (IsDisposed)
      {
        return;
      }
    }

    BeforeFire?.Invoke();
    try
    {
      TimerCallback(State);
    }
    catch (ObjectDisposedException)
    {
    }
  }

  public bool Change(TimeSpan dueTime, TimeSpan period) => !Disposed;

  public void Dispose()
  {
    lock (Lock)
    {
      IsDisposed = true;
    }
  }

  public ValueTask DisposeAsync()
  {
    Dispose();
    return ValueTask.CompletedTask;
  }
}

sealed class LineListener : TraceListener
{
  private readonly Lock Lock = new();
  private string Buffer = "";

  public string Text
  {
    get
    {
      lock (Lock)
      {
        return Buffer;
      }
    }
  }

  public override void Write(string? message)
  {
    lock (Lock)
    {
      Buffer += message;
    }
  }

  public override void WriteLine(string? message)
  {
    lock (Lock)
    {
      Buffer += message;
    }
  }
}

public class SynchronousTimeoutFixture
{
  [Timeout(10)]
  public static Task Only()
  {
    ((RecordingTimeProvider)TestRunner.TimeProvider).Advance(TimeSpan.FromMilliseconds(11));
    return Task.CompletedTask;
  }
}

[Timeout(10)]
public class PartialBudgetFixture
{
  public static Task Setup()
  {
    ((RecordingTimeProvider)TestRunner.TimeProvider).Advance(TimeSpan.FromMilliseconds(4));
    return Task.CompletedTask;
  }

  public static Task Only() => Task.CompletedTask;
}

public class NullTaskFixture
{
  public static Task Only() => null!;
}

public class FastTimeoutFixture
{
  [Timeout(60_000)]
  public static async Task Only() => await Task.CompletedTask;
}

public class NoBudgetFixture
{
  public static async Task Setup() => await Task.CompletedTask;

  public static async Task Only() => await Task.CompletedTask;
}

public class ThrowsTimeoutFixture
{
  public static async Task Only()
  {
    throw new TimeoutException("body timeout");
  }
}

public class LateFaultFixture
{
  public static TaskCompletionSource TaskCompletionSource = Gates.New();

  public static void Reset() => TaskCompletionSource = Gates.New();

  [Timeout(60_000)]
  public static async Task Only()
  {
    await TaskCompletionSource.Task;
    throw new InvalidOperationException("late boom");
  }
}

[Timeout(60_000)]
public class SetupHangFixture
{
  public static TaskCompletionSource TaskCompletionSource = Gates.New();
  public static int Body;
  public static int CleanUpCount;

  public static void Reset()
  {
    TaskCompletionSource = Gates.New();
    Body = 0;
    CleanUpCount = 0;
  }

  public static async Task Setup() => await TaskCompletionSource.Task;

  public static async Task CleanUp()
  {
    CleanUpCount++;
    await Task.CompletedTask;
  }

  public static async Task Only()
  {
    Body++;
    await Task.CompletedTask;
  }
}

public class CleanUpHangFixture
{
  public static TaskCompletionSource TaskCompletionSource = Gates.New();
  public static int Body;

  public static void Reset()
  {
    TaskCompletionSource = Gates.New();
    Body = 0;
  }

  public static async Task CleanUp() => await TaskCompletionSource.Task;

  public static async Task Only()
  {
    Body++;
    await Task.CompletedTask;
  }
}

[Timeout(60_000)]
public class SetupOnceHangFixture
{
  public static TaskCompletionSource TaskCompletionSource = Gates.New();
  public static int Body;

  public static void Reset()
  {
    TaskCompletionSource = Gates.New();
    Body = 0;
  }

  public static async Task SetupOnce() => await TaskCompletionSource.Task;

  public static async Task One()
  {
    Body++;
    await Task.CompletedTask;
  }

  public static async Task Two()
  {
    Body++;
    await Task.CompletedTask;
  }
}

[Timeout(60_000)]
public class CleanUpOnceHangFixture
{
  public static TaskCompletionSource TaskCompletionSource = Gates.New();

  public static int Entered;

  public static void Reset()
  {
    TaskCompletionSource = Gates.New();
    Entered = 0;
  }

  public static async Task SetupOnce() => await Task.CompletedTask;

  public static async Task CleanUpOnce()
  {
    Entered++;
    await TaskCompletionSource.Task;
  }

  public static async Task Only() => await Task.CompletedTask;
}

public sealed class CreateHangFixture : IAsyncDisposable
{
  public static TaskCompletionSource GateTaskCompletionSource = Gates.New();
  public static TaskCompletionSource DisposedTaskCompletionSource = Gates.New();
  public static int Started;

  public static void Reset()
  {
    GateTaskCompletionSource = Gates.New();
    DisposedTaskCompletionSource = Gates.New();
    Started = 0;
  }

  public static async Task<CreateHangFixture> CreateAsync()
  {
    Started++;
    await GateTaskCompletionSource.Task;
    return new CreateHangFixture();
  }

  public ValueTask DisposeAsync()
  {
    DisposedTaskCompletionSource.TrySetResult();
    return ValueTask.CompletedTask;
  }
}

[Timeout(60_000)]
public class UsesCreateHangFixture
{
  public static async Task Only()
  {
    _ = await SessionFixture.GetAsync<CreateHangFixture>();
  }
}

public class FaultAtFireFixture
{
  public static TaskCompletionSource TaskCompletionSource = new();

  public static void Reset() => TaskCompletionSource = new();

  [Timeout(60_000)]
  public static async Task Only() => await TaskCompletionSource.Task;
}

public sealed class RetryAfterTimeoutFixture : IAsyncDisposable
{
  public static TaskCompletionSource TaskCompletionSource = Gates.New();
  public static int Started;

  public static void Reset()
  {
    TaskCompletionSource = Gates.New();
    Started = 0;
  }

  public static async Task<RetryAfterTimeoutFixture> CreateAsync()
  {
    int attempt = Interlocked.Increment(ref Started);
    if (attempt == 1)
    {
      await TaskCompletionSource.Task;
    }

    return new RetryAfterTimeoutFixture();
  }

  public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

[Timeout(60_000)]
public class TimesOutCreateFixture
{
  public static async Task First()
  {
    _ = await SessionFixture.GetAsync<RetryAfterTimeoutFixture>();
  }
}

public class RetriesCreateFixture
{
  public static async Task Second()
  {
    RetryAfterTimeoutFixture retryAfterTimeoutFixture = await SessionFixture.GetAsync<RetryAfterTimeoutFixture>();
    retryAfterTimeoutFixture.ShouldNotBeNull();
  }
}

static class Gates
{
  public static TaskCompletionSource New() =>
    new(TaskCreationOptions.RunContinuationsAsynchronously);
}
