namespace TimeWarp.Jaribu;

#region Purpose
// Stops waiting on in-flight tests, hooks, and session fixtures when a run is cancelled.
#endregion

#region Design
// Test methods and once-hooks stay parameterless. Invoke does not supply a
// CancellationToken argument, so a test that declares one still fails parameter
// count. The runner stops waiting when the caller token fires. A method that
// blocks the thread without awaiting still runs to completion.
//
// Cancelled wins over Timeout when both are signaled. A Timeout attribute with
// no cancellation still reports Timeout. The wait uses CancellationTokenSource
// and TimeProvider. Disposing that source disposes the timer when the wait ends.
// The timeout signal resumes the wait after the timer callback returns.
// A fault stored before that signal is the node outcome. A task abandoned by timeout
// is observed. A fault already stored on it is thrown so the node reports that
// fault. A fault that arrives later is traced. A success that loses to the
// timeout token is Timeout.
//
// Parameterless tests read TestRunner.AmbientCancellationToken. A timed body
// gets a linked token in its own async scope. Signal it when the existing wait
// decides Timeout, so cooperative cancellation cannot change the node outcome.
// Signal on caller cancellation too. The wait can resume before the linked
// token registration runs. Outside a run the property returns CancellationToken.None.
// Cancellation callbacks may outlive the wait. CleanUp sees the run token.
// The ambient token lets SessionFixture.GetAsync observe the active run without
// a new argument at every call site. An explicit token on GetAsync wins.
// Late create and dispose tasks are observed so cancellation does not surface
// as an unobserved exception, and a create that finishes late is disposed.
// Body and hook tasks abandoned by the wait are observed the same way, without
// disposing their result. CleanUp may overlap that still-running body.

// Resume after the timer callback returns. A fault stored in that callback
// is then visible to MarkTimedOut, instead of racing the callback's stack.
#endregion

public static partial class TestRunner
{
  private static readonly AsyncLocal<CancellationToken> AmbientCancellationAsyncLocal = new();

  public static CancellationToken AmbientCancellationToken => AmbientCancellationAsyncLocal.Value;

  private sealed class TimedBodyScope : IDisposable
  {
    private readonly CancellationTokenSource CancellationTokenSource;
    private readonly CancellationScope CancellationScope;
    private bool Disposed;

    public TimedBodyScope(CancellationToken cancellationToken)
    {
      CancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
      CancellationScope = new(CancellationTokenSource.Token);
    }

    public bool CancelBody { get; set; }

    public void Dispose()
    {
      if (Disposed)
      {
        return;
      }

      Disposed = true;
      CancellationScope.Dispose();
      if (CancelBody)
      {
        ObserveAbandoned(CancelAndDisposeAsync());
      }
      else
      {
        CancellationTokenSource.Dispose();
      }
    }

    private async Task CancelAndDisposeAsync()
    {
      using (CancellationTokenSource)
      {
        await CancellationTokenSource.CancelAsync().ConfigureAwait(false);
      }
    }
  }

  private enum WaitKind
  {
    Completed,
    Cancelled,
    TimedOut
  }

  private sealed class CancellationScope : IDisposable
  {
    private readonly CancellationToken CancellationToken;
    private bool Disposed;

    public CancellationScope(CancellationToken cancellationToken)
    {
      CancellationToken = AmbientCancellationAsyncLocal.Value;
      AmbientCancellationAsyncLocal.Value = cancellationToken;
    }

    public void Dispose()
    {
      if (Disposed)
      {
        return;
      }

      Disposed = true;
      AmbientCancellationAsyncLocal.Value = CancellationToken;
    }
  }

  private static async Task<WaitKind> WaitForCompletionAsync(
    Task task,
    TimeSpan? remaining,
    TimeProvider timeProvider,
    CancellationToken cancellationToken,
    bool disposeAbandonedResult = false)
  {
    ArgumentNullException.ThrowIfNull(task);
    if (!cancellationToken.CanBeCanceled && remaining is null)
    {
      await task.ConfigureAwait(false);
      return WaitKind.Completed;
    }

    if (remaining is null)
    {
      try
      {
        await task.WaitAsync(cancellationToken).ConfigureAwait(false);
        return cancellationToken.IsCancellationRequested
          ? MarkCancelled(task, disposeAbandonedResult)
          : WaitKind.Completed;
      }
      catch (Exception) when (cancellationToken.IsCancellationRequested)
      {
        return MarkCancelled(task, disposeAbandonedResult);
      }
    }

    if (remaining.Value <= TimeSpan.Zero)
    {
      return cancellationToken.IsCancellationRequested
        ? MarkCancelled(task, disposeAbandonedResult)
        : MarkTimedOut(task, disposeAbandonedResult);
    }

    using CancellationTokenSource cancellationTokenSource = new(remaining.Value, timeProvider);
    CancellationTokenRegistration timeoutRegistrationCancellationTokenRegistration = default;
    CancellationTokenRegistration callerRegistrationCancellationTokenRegistration = default;
    try
    {
      TaskCompletionSource<bool> taskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      timeoutRegistrationCancellationTokenRegistration = cancellationTokenSource.Token.UnsafeRegister(
        static state => ((TaskCompletionSource<bool>)state!).TrySetResult(true),
        taskCompletionSource);
      if (cancellationToken.CanBeCanceled)
      {
        callerRegistrationCancellationTokenRegistration = cancellationToken.UnsafeRegister(
          static state => ((TaskCompletionSource<bool>)state!).TrySetResult(true),
          taskCompletionSource);
      }

      if (task.IsCompleted)
      {
        taskCompletionSource.TrySetResult(true);
      }
      else
      {
        _ = task.ContinueWith(
          static (_, state) => ((TaskCompletionSource<bool>)state!).TrySetResult(true),
          taskCompletionSource,
          CancellationToken.None,
          TaskContinuationOptions.ExecuteSynchronously,
          TaskScheduler.Default);
      }

      await taskCompletionSource.Task.ConfigureAwait(false);
      if (cancellationToken.IsCancellationRequested)
      {
        return MarkCancelled(task, disposeAbandonedResult);
      }

      if (cancellationTokenSource.IsCancellationRequested)
      {
        return MarkTimedOut(task, disposeAbandonedResult);
      }

      await task.ConfigureAwait(false);
      return WaitKind.Completed;
    }
    finally
    {
      await timeoutRegistrationCancellationTokenRegistration.DisposeAsync().ConfigureAwait(false);
      await callerRegistrationCancellationTokenRegistration.DisposeAsync().ConfigureAwait(false);
    }
  }

  private static int ExitCodeFor(TestRunStats testRunStats, CancellationToken cancellationToken)
  {
    if (cancellationToken.IsCancellationRequested || !testRunStats.Success)
    {
      return 1;
    }

    return 0;
  }

  internal static void ObserveAbandoned(Task task, bool disposeResult = false)
  {
    ArgumentNullException.ThrowIfNull(task);
    if (task.IsCompleted)
    {
      ObserveCompleted(task, disposeResult);
      return;
    }

    _ = task.ContinueWith(
      static (completed, state) => ObserveCompleted(completed, state is true),
      disposeResult,
      CancellationToken.None,
      TaskContinuationOptions.ExecuteSynchronously,
      TaskScheduler.Default);
  }

  private static WaitKind MarkCancelled(Task task, bool disposeResult = false)
  {
    ObserveAbandoned(task, disposeResult);
    return WaitKind.Cancelled;
  }

  private static WaitKind MarkTimedOut(Task task, bool disposeResult)
  {
    if (task.IsFaulted)
    {
      Exception exception = task.Exception?.GetBaseException()
        ?? new TimeoutException("Timed out.");
      _ = task.Exception;
      ExceptionDispatchInfo.Capture(exception).Throw();
    }

    ObserveAbandoned(task, disposeResult);
    return WaitKind.TimedOut;
  }

  private static void ObserveCompleted(Task completed, bool disposeResult)
  {
    Exception? exception = completed.Exception;
    if (exception is not null)
    {
      Trace.TraceError("Abandoned task faulted: {0}", exception.GetBaseException());
    }

    if (disposeResult && completed.Status == TaskStatus.RanToCompletion)
    {
      DisposeAbandonedResult(completed);
    }
  }

  private static void DisposeAbandonedResult(Task task)
  {
    PropertyInfo? propertyInfo = task.GetType().GetProperty("Result");
    if (propertyInfo?.GetValue(task) is not IAsyncDisposable asyncDisposable)
    {
      return;
    }

    try
    {
      ValueTask pending = asyncDisposable.DisposeAsync();
      if (!pending.IsCompletedSuccessfully)
      {
        _ = pending.AsTask().ContinueWith(
          static inner => _ = inner.Exception,
          CancellationToken.None,
          TaskContinuationOptions.OnlyOnFaulted,
          TaskScheduler.Default);
      }
    }
#pragma warning disable CA1031 // Late dispose is not a node. Record it so the abandoned path cannot crash the process.
    catch (Exception exception)
#pragma warning restore CA1031
    {
      Trace.TraceError("Abandoned fixture dispose failed: {0}", exception);
    }
  }
}
