namespace TimeWarp.Jaribu;

#region Purpose
// Serialize creation per type. Cache failures within this session, except for
// timeouts and cancellation. Dispose a late result if its session has ended.
#endregion

public sealed partial class TestSession
{
  private readonly Dictionary<Type, FixtureEntry> Entries = [];
  private readonly List<(Type Type, IAsyncDisposable Instance)> CreationOrder = [];

  internal async Task<T> GetAsync<T>(CancellationToken cancellationToken)
    where T : class, IAsyncDisposable
  {
    CancellationToken effectiveTokenCancellationToken = cancellationToken.CanBeCanceled
      ? cancellationToken
      : TestRunner.AmbientCancellationToken;
    Type fixtureType = typeof(T);
    FixtureEntry fixtureEntry;

    lock (SessionLock)
    {
      ObjectDisposedException.ThrowIf(References == 0, this);
      if (!Entries.TryGetValue(fixtureType, out FixtureEntry? foundFixtureEntry))
      {
        foundFixtureEntry = new FixtureEntry(SessionFixture.Factory(fixtureType));
        Entries.Add(fixtureType, foundFixtureEntry);
      }

      fixtureEntry = foundFixtureEntry;
      if (fixtureEntry.Instance is T existing)
      {
        return existing;
      }

      if (fixtureEntry.Exception is not null)
      {
        TestRunner.ThrowFixtureFailure(new(TestRunner.InvocationKind.FixtureFailed, fixtureEntry.Exception));
      }
    }

    await fixtureEntry.SemaphoreSlim.WaitAsync(effectiveTokenCancellationToken).ConfigureAwait(false);
    try
    {
      lock (SessionLock)
      {
        ObjectDisposedException.ThrowIf(References == 0, this);
        if (fixtureEntry.Instance is T existing)
        {
          return existing;
        }

        if (fixtureEntry.Exception is not null)
        {
          TestRunner.ThrowFixtureFailure(new(TestRunner.InvocationKind.FixtureFailed, fixtureEntry.Exception));
        }
      }

      effectiveTokenCancellationToken.ThrowIfCancellationRequested();
      TestRunner.InvocationOutcome invocationOutcome = await TestRunner.InvokeAsync(
        fixtureEntry.MethodInfo, null, TestRunner.CurrentHookTimeoutMilliseconds,
        TestRunner.InvocationSite.Fixture, effectiveTokenCancellationToken).ConfigureAwait(false);
      if (invocationOutcome.InvocationKind == TestRunner.InvocationKind.Cancelled)
      {
        throw new OperationCanceledException(effectiveTokenCancellationToken);
      }

      if (invocationOutcome.InvocationKind == TestRunner.InvocationKind.TimedOut)
      {
        TestRunner.ThrowFixtureFailure(invocationOutcome);
      }

      try
      {
        if (invocationOutcome.Exception is Exception failureException)
        {
          ExceptionDispatchInfo.Capture(failureException).Throw();
        }

        Task<T> typed = (Task<T>)invocationOutcome.Task!;
        T created = await typed.ConfigureAwait(false)
          ?? throw new InvalidOperationException(
            $"CreateAsync on '{fixtureType.FullName}' returned a null fixture instance.");

        bool sessionStillCurrent;
        lock (SessionLock)
        {
          sessionStillCurrent = References > 0;
          if (sessionStillCurrent)
          {
            fixtureEntry.Instance = created;
            fixtureEntry.Exception = null;
            CreationOrder.Add((fixtureType, created));
          }
        }

        if (!sessionStillCurrent)
        {
          await created.DisposeAsync().ConfigureAwait(false);
          throw new InvalidOperationException(
            $"Test session ended while session fixture '{fixtureType.Name}' was being created. " +
            "The orphaned instance was disposed.");
        }

        return created;
      }
      catch (OperationCanceledException) when (effectiveTokenCancellationToken.IsCancellationRequested)
      {
        throw;
      }
      catch (Exception exception)
      {
        lock (SessionLock)
        {
          if (References > 0)
          {
            fixtureEntry.Exception = exception;
          }
        }

        TestRunner.ThrowFixtureFailure(new(TestRunner.InvocationKind.FixtureFailed, exception));
        throw;
      }
    }
    finally
    {
      fixtureEntry.SemaphoreSlim.Release();
    }
  }

  private sealed class FixtureEntry
  {
    public FixtureEntry(MethodInfo methodInfo)
    {
      MethodInfo = methodInfo;
    }

    public MethodInfo MethodInfo { get; }
    public object? Instance { get; set; }
    public Exception? Exception { get; set; }
    public SemaphoreSlim SemaphoreSlim { get; } = new(1, 1);
  }
}
