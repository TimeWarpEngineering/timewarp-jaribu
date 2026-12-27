#region Purpose
// Scenario fixtures for cancellation. These classes are not registered.
#endregion

#region Design
// Each fixture blocks on a TaskCompletionSource the meta-test releases.
// A delay would hide a missed cancel behind the runner timeout.
// SyncThrowCleanUpOnceFixture does not block. It throws before returning a task.
#endregion

namespace TestRunner_;

public class HoldPairFixture
{
  public static CancellationTokenSource CancellationTokenSource = new();
  public static TaskCompletionSource TaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  public static int Entered;
  public static int Finished;

  public static async Task First_Should_Block()
  {
    Entered++;
    CancellationTokenSource.Cancel();
    await TaskCompletionSource.Task;
    Finished++;
  }

  public static async Task Second_Should_NotStart()
  {
    Entered++;
    CancellationTokenSource.Cancel();
    await TaskCompletionSource.Task;
    Finished++;
  }
}

public class LaterClassFixture
{
  public static int Entered;

  public static async Task Should_NotStart()
  {
    Entered++;
    await Task.CompletedTask;
  }
}

public class QuickFixture
{
  public static int Entered;

  public static async Task Should_NotStart()
  {
    Entered++;
    await Task.CompletedTask;
  }
}

public class TimeoutHoldFixture
{
  public static TaskCompletionSource TaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);

  [Timeout(150)]
  public static async Task Hold_Should_Timeout()
  {
    await TaskCompletionSource.Task;
  }
}

public class CancelBeatsTimeoutFixture
{
  public static CancellationTokenSource CancellationTokenSource = new();
  public static TaskCompletionSource TaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  public static int Entered;

  [Timeout(10000)]
  public static async Task Hold_Should_BeCancelled()
  {
    Entered++;
    CancellationTokenSource.Cancel();
    await TaskCompletionSource.Task;
  }
}

public class SetupHoldFixture
{
  public static CancellationTokenSource CancellationTokenSource = new();
  public static TaskCompletionSource TaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  public static int Body;
  public static int SetupFinished;
  public static int CleanUpEntered;

  public static void Bind(CancellationTokenSource cancellationTokenSource, TaskCompletionSource taskCompletionSource)
  {
    CancellationTokenSource = cancellationTokenSource;
    TaskCompletionSource = taskCompletionSource;
    Body = 0;
    SetupFinished = 0;
    CleanUpEntered = 0;
  }

  public static async Task Setup()
  {
    CancellationTokenSource.Cancel();
    await TaskCompletionSource.Task;
    SetupFinished++;
  }

  public static async Task CleanUp()
  {
    CleanUpEntered++;
    await Task.CompletedTask;
  }

  public static async Task Body_Should_NotRun()
  {
    Body++;
    await Task.CompletedTask;
  }
}

public class SetupOnceHoldFixture
{
  public static CancellationTokenSource CancellationTokenSource = new();
  public static TaskCompletionSource TaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  public static int Body;
  public static int CleanUpOnceEntered;

  public static void Bind(CancellationTokenSource cancellationTokenSource, TaskCompletionSource taskCompletionSource)
  {
    CancellationTokenSource = cancellationTokenSource;
    TaskCompletionSource = taskCompletionSource;
    Body = 0;
    CleanUpOnceEntered = 0;
  }

  public static async Task SetupOnce()
  {
    CancellationTokenSource.Cancel();
    await TaskCompletionSource.Task;
  }

  public static async Task CleanUpOnce()
  {
    CleanUpOnceEntered++;
    await Task.CompletedTask;
  }

  [Input(1)]
  [Input(2)]
  public static Task First_Should_NotRun(int value)
  {
    Body += value;
    return Task.CompletedTask;
  }

  [Input(3)]
  [Input(4)]
  public static Task Second_Should_NotRun(int value)
  {
    Body += value;
    return Task.CompletedTask;
  }
}

public class SyncThrowCleanUpOnceFixture
{
  public static CancellationTokenSource CancellationTokenSource = new();
  public static int Body;
  public static int CleanUpOnceEntered;

  public static void Bind(CancellationTokenSource cancellationTokenSource)
  {
    CancellationTokenSource = cancellationTokenSource;
    Body = 0;
    CleanUpOnceEntered = 0;
  }

  public static Task SetupOnce() => Task.CompletedTask;

  public static Task CleanUpOnce()
  {
    CleanUpOnceEntered++;
    throw new InvalidOperationException("CleanUpOnce sync");
  }

  public static async Task Body_Should_Cancel()
  {
    Body++;
    CancellationTokenSource.Cancel();
    await Task.CompletedTask;
  }
}

public class CleanUpHoldFixture
{
  public static CancellationTokenSource CancellationTokenSource = new();
  public static TaskCompletionSource TaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  public static int Body;
  private static bool SkipBody;

  public static void Bind(CancellationTokenSource cancellationTokenSource, TaskCompletionSource taskCompletionSource, bool skip)
  {
    CancellationTokenSource = cancellationTokenSource;
    TaskCompletionSource = taskCompletionSource;
    Body = 0;
    SkipBody = skip;
  }

  public static async Task Body_Should_Run()
  {
    Body++;
    if (SkipBody)
    {
      TestRunner.Skip("Prerequisite unavailable");
    }

    await Task.CompletedTask;
  }

  public static Task CleanUp()
  {
    CancellationTokenSource.Cancel();
    return TaskCompletionSource.Task;
  }
}

public sealed class SlowCreateFixture : IAsyncDisposable
{
  public static int Entered;
  public static int Finished;
  public static TaskCompletionSource StartedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  public static TaskCompletionSource ReleaseTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public static void Reset(TaskCompletionSource startedTaskCompletionSource, TaskCompletionSource releaseTaskCompletionSource)
  {
    Entered = 0;
    Finished = 0;
    StartedTaskCompletionSource = startedTaskCompletionSource;
    ReleaseTaskCompletionSource = releaseTaskCompletionSource;
  }

  public static async Task<SlowCreateFixture> CreateAsync()
  {
    Entered++;
    StartedTaskCompletionSource.TrySetResult();
    await ReleaseTaskCompletionSource.Task;
    Finished++;
    return new SlowCreateFixture();
  }

  public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

public sealed class FaultBeforeCancellationFixture : IAsyncDisposable
{
  public static Task<FaultBeforeCancellationFixture> CreateAsync() => Task.FromResult(new FaultBeforeCancellationFixture());

  public ValueTask DisposeAsync() => ValueTask.FromException(new InvalidOperationException("dispose before cancellation"));
}

public sealed class SlowDisposeFixture : IAsyncDisposable
{
  public static int Entered;
  public static int Finished;
  public static TaskCompletionSource StartedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  public static TaskCompletionSource ReleaseTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public static void Reset(TaskCompletionSource startedTaskCompletionSource, TaskCompletionSource releaseTaskCompletionSource)
  {
    Entered = 0;
    Finished = 0;
    StartedTaskCompletionSource = startedTaskCompletionSource;
    ReleaseTaskCompletionSource = releaseTaskCompletionSource;
  }

  public static Task<SlowDisposeFixture> CreateAsync() => Task.FromResult(new SlowDisposeFixture());

  public async ValueTask DisposeAsync()
  {
    Entered++;
    StartedTaskCompletionSource.TrySetResult();
    await ReleaseTaskCompletionSource.Task;
    Finished++;
  }
}

public sealed class FirstCancelledDisposeFixture : IAsyncDisposable
{
  public static int Entered;
  public static TaskCompletionSource ReleaseTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  public static TaskCompletionSource FinishedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public static void Reset(TaskCompletionSource releaseTaskCompletionSource, TaskCompletionSource finishedTaskCompletionSource)
  {
    Entered = 0;
    ReleaseTaskCompletionSource = releaseTaskCompletionSource;
    FinishedTaskCompletionSource = finishedTaskCompletionSource;
  }

  public static Task<FirstCancelledDisposeFixture> CreateAsync() =>
    Task.FromResult(new FirstCancelledDisposeFixture());

  public async ValueTask DisposeAsync()
  {
    Entered++;
    await ReleaseTaskCompletionSource.Task;
    FinishedTaskCompletionSource.TrySetResult();
  }
}

public sealed class SecondCancelledDisposeFixture : IAsyncDisposable
{
  public static int Entered;
  public static TaskCompletionSource ReleaseTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  public static TaskCompletionSource FinishedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public static void Reset(TaskCompletionSource releaseTaskCompletionSource, TaskCompletionSource finishedTaskCompletionSource)
  {
    Entered = 0;
    ReleaseTaskCompletionSource = releaseTaskCompletionSource;
    FinishedTaskCompletionSource = finishedTaskCompletionSource;
  }

  public static Task<SecondCancelledDisposeFixture> CreateAsync() =>
    Task.FromResult(new SecondCancelledDisposeFixture());

  public async ValueTask DisposeAsync()
  {
    Entered++;
    await ReleaseTaskCompletionSource.Task;
    FinishedTaskCompletionSource.TrySetResult();
  }
}
