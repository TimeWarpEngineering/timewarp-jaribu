namespace TimeWarp.Jaribu;

#region Purpose
// Share fixtures across the runs in one logical session.
#endregion

#region Design
// The initial reference belongs to the host, or to the first standalone run.
// Every additional run holds a reference until its own cleanup. Only the last
// release disposes fixtures. Restore the caller's ambient value synchronously
// before returning a task, since AsyncLocal writes do not flow back up awaits.
// Cancellation stops waiting but still enters every DisposeAsync. Trace faults
// already collected and observe pending tasks because callers handle cancellation.
#endregion

public sealed partial class TestSession : IAsyncDisposable
{
  private static readonly AsyncLocal<TestSession?> AmbientAsyncLocal = new();
  private readonly Lock SessionLock = new();
  private TestSession? PreviousTestSession;
  private int References = 1;
  private bool HostEnded;

  internal static TestSession? CurrentTestSession => AmbientAsyncLocal.Value;

  internal static TestSession Begin()
  {
    TestSession testSession = new() { PreviousTestSession = CurrentTestSession };
    AmbientAsyncLocal.Value = testSession;
    return testSession;
  }

  public static IDisposable Enter(TestSession? testSession)
  {
    Scope scope = new(CurrentTestSession);
    AmbientAsyncLocal.Value = testSession;
    return scope;
  }

  private sealed class Scope(TestSession? previousTestSession) : IDisposable
  {
    public void Dispose() => AmbientAsyncLocal.Value = previousTestSession;
  }

  internal static TestSession BeginRun()
  {
    if (CurrentTestSession is not TestSession testSession)
    {
      return Begin();
    }

    lock (testSession.SessionLock)
    {
      ObjectDisposedException.ThrowIf(testSession.References == 0, testSession);
      testSession.References++;
    }

    return testSession;
  }

  public ValueTask DisposeAsync() => new(EndAsync(CancellationToken.None));

  internal Task EndAsync(CancellationToken cancellationToken)
  {
    if (CurrentTestSession == this)
    {
      AmbientAsyncLocal.Value = PreviousTestSession;
    }

    lock (SessionLock)
    {
      if (HostEnded)
      {
        return Task.CompletedTask;
      }

      HostEnded = true;
    }

    return ReleaseAsync(cancellationToken);
  }

  internal Task ReleaseAsync(CancellationToken cancellationToken)
  {
    lock (SessionLock)
    {
      if (--References > 0)
      {
        return Task.CompletedTask;
      }

      Entries.Clear();
    }

    return DisposeCreatedAsync(cancellationToken);
  }

  private async Task DisposeCreatedAsync(CancellationToken cancellationToken)
  {
    List<Exception> errors = [];
    bool cancelled = false;
    for (int index = CreationOrder.Count - 1; index >= 0; index--)
    {
      (Type type, IAsyncDisposable asyncDisposable) = CreationOrder[index];
      Task? disposeTask = null;
      try
      {
        disposeTask = asyncDisposable.DisposeAsync().AsTask();
        await disposeTask.WaitAsync(cancellationToken).ConfigureAwait(false);
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
        cancelled = true;
        if (disposeTask is not null)
        {
          TestRunner.ObserveAbandoned(disposeTask);
        }
      }
      catch (Exception exception)
      {
        errors.Add(WrapDisposeFailure(type, exception));
      }
    }

    CreationOrder.Clear();
    if (cancelled)
    {
      foreach (Exception exception in errors)
      {
        Trace.TraceError("Session disposal failed before cancellation was reported: {0}", exception);
      }

      throw new OperationCanceledException(cancellationToken);
    }

    if (errors.Count == 1)
    {
      ExceptionDispatchInfo.Capture(errors[0]).Throw();
    }
    else if (errors.Count > 1)
    {
      throw new AggregateException(
        "One or more session fixtures failed to dispose.",
        errors);
    }
  }

  private static InvalidOperationException WrapDisposeFailure(Type type, Exception exception)
  {
    return new InvalidOperationException(
      $"Session fixture '{type.FullName}' DisposeAsync failed: {exception.Message}",
      exception);
  }
}
