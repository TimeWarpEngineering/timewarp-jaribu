namespace TimeWarp.Jaribu;

#region Purpose
// Session-scoped fixture registry: explicit RegisterSessionFixture + lazy
// SessionFixture.GetAsync, disposed when the outermost session ends.
// Amortizes expensive fixtures (e.g. DistributedApplication) across classes.
#endregion

#region Design
// Host depth (BeginSession / End) and run leases (lone RunTestsAsync) share one
// lock. A run lease is taken only when host depth is zero, inside that lock.
// Overlapping lone runs each take a lease. Dispose starts when both depths hit
// zero, in reverse creation order. Registrations survive across sessions.
//
// Clear() is the process-wide meta-test reset. It drops registrations, zeroes
// both depths, and bumps the clear epoch and the create generation. It does not
// dispose, and it throws while an instance is live. A host end that captured
// the epoch from before Clear returns without throwing. Public hosts pass that
// epoch to EndTestSessionAsync(long). The parameterless EndTestSessionAsync
// throws when host depth is already zero.
//
// Create is lazy on first GetAsync per type within a session (single-flight via
// per-type SemaphoreSlim). Classes that never call GetAsync never create.
// Failed CreateAsync is sticky for the rest of the session (rethrow same
// exception; no second create attempt) so partial boots do not retry.
// A create timeout is not sticky. It used the caller class's hook budget,
// so a later class retries under its own budget or with none.
//
// A generation counter guards the create/end race: create holds only the
// per-type gate, so a session can fully end while CreateAsync is in flight
// (e.g. a [Timeout]-abandoned task). If the generation changed by store time,
// the orphan instance is disposed and GetAsync throws instead of caching a
// fixture that belongs to a dead session.
//
// Authors must not dispose session fixtures in CleanUpOnce — the session owns
// dispose. CleanUpOnce may null local references only.
//
// Create and dispose observe the caller token, or the run's ambient token when
// GetAsync is called without one. A cancelled wait does not cache the fixture.
// The in-flight task is observed, and a late instance is disposed.
// A cancelled end starts dispose for every created fixture, observes each task,
// and then throws, so a later fixture is not detached and leaked.
// CreateAsync uses the ambient hook timeout and is awaited as Task<T>.
// A non-generic Task or a null result is a fixture-creation error.
// The result is not read through reflection. A timeout or a create fault is
// marked so the test node stays Timeout or Error. The timeout is not stored
// on the entry. A late instance is disposed. An orphan from a session that
// ended during create is a fixture-creation error.
//
// MTP: CreateTestSessionAsync → Begin (keeps the epoch); Close → End(epoch).
// Standalone: RunAllTests wraps begin/end; lone RunTestsAsync takes a run lease
// when no host session is active. Inner runs under a host do not.

// The session ended (or a new one began) while CreateAsync was in
// flight; the instance belongs to a dead session — dispose the orphan.
// Sticky failures are per-session; never record one against a session
// that ended (or was replaced) while create was in flight.
// A timeout belongs to the caller class's budget, so a later class retries.
#endregion

public static partial class SessionFixture
{
  private static readonly Lock RegistryLock = new();
  private static readonly Dictionary<Type, FixtureEntry> Registry = [];
  private static readonly List<Type> CreationOrder = [];
  private static int HostDepth;
  private static int RunDepth;
  private static long ClearEpoch;
  private static int Generation;

  private static bool SessionIsOpen()
  {
    return HostDepth > 0 || RunDepth > 0;
  }

  public static async Task<T> GetAsync<T>(CancellationToken cancellationToken = default)
    where T : class, IAsyncDisposable
  {
    CancellationToken effectiveTokenCancellationToken = cancellationToken.CanBeCanceled
      ? cancellationToken
      : TestRunner.AmbientCancellationToken;
    Type fixtureType = typeof(T);
    FixtureEntry fixtureEntry;
    int generation;

    lock (RegistryLock)
    {
      generation = Generation;
      if (!SessionIsOpen())
      {
        throw new InvalidOperationException(
          $"No active test session. SessionFixture.GetAsync<{fixtureType.Name}>() " +
          "requires BeginTestSession / RunTestsAsync / RunAllTests / MTP session.");
      }

      if (!Registry.TryGetValue(fixtureType, out FixtureEntry? foundFixtureEntry))
      {
        throw new InvalidOperationException(
          $"Session fixture '{fixtureType.Name}' is not registered.\n" +
          $"Call TestRunner.RegisterSessionFixture<{fixtureType.Name}>() from a [ModuleInitializer]\n" +
          "alongside RegisterTests. See Jaribu session fixtures docs.");
      }

      fixtureEntry = foundFixtureEntry;
      if (fixtureEntry.Instance is T existing)
      {
        return existing;
      }

      if (fixtureEntry.Exception is not null)
      {
        ExceptionDispatchInfo.Capture(fixtureEntry.Exception).Throw();
      }
    }

    await fixtureEntry.SemaphoreSlim.WaitAsync(effectiveTokenCancellationToken).ConfigureAwait(false);
    try
    {
      lock (RegistryLock)
      {
        if (fixtureEntry.Instance is T existing)
        {
          return existing;
        }

        if (fixtureEntry.Exception is not null)
        {
          ExceptionDispatchInfo.Capture(fixtureEntry.Exception).Throw();
        }
      }

      try
      {
        T created = await InvokeCreateAsync<T>(fixtureEntry.MethodInfo, effectiveTokenCancellationToken).ConfigureAwait(false);

        bool sessionStillCurrent;
        lock (RegistryLock)
        {
          sessionStillCurrent = SessionIsOpen() && Generation == generation;
          if (sessionStillCurrent)
          {
            fixtureEntry.Instance = created;
            fixtureEntry.Exception = null;
            CreationOrder.Add(fixtureType);
          }
        }

        if (!sessionStillCurrent)
        {
          await created.DisposeAsync().ConfigureAwait(false);
          throw FailureMark.Mark(
            new InvalidOperationException(
              $"Test session ended while session fixture '{fixtureType.Name}' was being created. " +
              "The orphaned instance was disposed."),
            FailureMark.FixtureCreation);
        }

        return created;
      }
      catch (OperationCanceledException) when (effectiveTokenCancellationToken.IsCancellationRequested)
      {
        throw;
      }
      catch (Exception exception)
      {
        lock (RegistryLock)
        {
          if (SessionIsOpen() &&
              Generation == generation &&
              !FailureMark.Is(exception, FailureMark.FixtureCreationTimeout))
          {
            fixtureEntry.Exception = exception;
          }
        }

        throw;
      }
    }
    finally
    {
      fixtureEntry.SemaphoreSlim.Release();
    }
  }

  internal static void Register(Type fixtureType)
  {
    ArgumentNullException.ThrowIfNull(fixtureType);

    if (!typeof(IAsyncDisposable).IsAssignableFrom(fixtureType))
    {
      throw new InvalidOperationException(
        $"Session fixture '{fixtureType.FullName}' must implement IAsyncDisposable.");
    }

    if (fixtureType.IsAbstract || fixtureType.IsInterface)
    {
      throw new InvalidOperationException(
        $"Session fixture '{fixtureType.FullName}' must be a concrete class.");
    }

    MethodInfo methodInfo = ResolveCreateFactory(fixtureType);

    lock (RegistryLock)
    {
      if (Registry.ContainsKey(fixtureType))
      {
        throw new InvalidOperationException(
          $"Session fixture '{fixtureType.FullName}' is already registered. " +
          "Double-registration is not allowed; register once from a [ModuleInitializer].");
      }

      Registry[fixtureType] = new FixtureEntry(methodInfo);
    }
  }

  internal static void Clear()
  {
    lock (RegistryLock)
    {
      foreach (KeyValuePair<Type, FixtureEntry> keyValuePair in Registry)
      {
        if (keyValuePair.Value.Instance is not null)
        {
          throw new InvalidOperationException(
            $"Cannot clear session fixtures: '{keyValuePair.Key.FullName}' has a live instance. " +
            "End the session first (EndTestSessionAsync) so it is disposed.");
        }
      }

      foreach (FixtureEntry fixtureEntry in Registry.Values)
      {
        fixtureEntry.Exception = null;
      }

      Registry.Clear();
      CreationOrder.Clear();
      HostDepth = 0;
      RunDepth = 0;
      ClearEpoch++;
      Generation++;
    }
  }

  internal static long BeginSession()
  {
    lock (RegistryLock)
    {
      HostDepth++;
      return ClearEpoch;
    }
  }

  internal static bool TryBeginRunLease(out long clearEpoch)
  {
    lock (RegistryLock)
    {
      clearEpoch = ClearEpoch;
      if (HostDepth > 0)
      {
        return false;
      }

      RunDepth++;
      return true;
    }
  }

  private static MethodInfo ResolveCreateFactory(Type fixtureType)
  {
    const BindingFlags bindingFlags =
      BindingFlags.Public |
      BindingFlags.NonPublic |
      BindingFlags.Static |
      BindingFlags.Instance |
      BindingFlags.DeclaredOnly;

    List<MethodInfo> named = [];
    Type? currentType = fixtureType;
    while (currentType is not null && currentType != typeof(object))
    {
      foreach (MethodInfo currentMethodInfo in currentType.GetMethods(bindingFlags))
      {
        if (currentMethodInfo.Name == "CreateAsync")
        {
          named.Add(currentMethodInfo);
        }
      }

      if (named.Count > 0)
      {
        break;
      }

      currentType = currentType.BaseType;
    }

    if (named.Count == 0)
    {
      throw new InvalidOperationException(
        $"Session fixture '{fixtureType.FullName}' must declare " +
        $"'public static Task<{fixtureType.Name}> CreateAsync()' (parameterless).");
    }

    if (named.Count > 1)
    {
      throw new InvalidOperationException(
        $"Session fixture '{fixtureType.FullName}' has multiple methods named 'CreateAsync'. " +
        "Exactly one 'public static Task<T> CreateAsync()' is required.");
    }

    MethodInfo methodInfo = named[0];
    Type expectedReturnType = typeof(Task<>).MakeGenericType(fixtureType);

    if (!methodInfo.IsPublic ||
        !methodInfo.IsStatic ||
        methodInfo.IsGenericMethodDefinition ||
        methodInfo.GetParameters().Length != 0 ||
        methodInfo.ReturnType != expectedReturnType)
    {
      throw new InvalidOperationException(
        $"Session fixture '{fixtureType.FullName}' method 'CreateAsync' must be " +
        $"'public static Task<{fixtureType.Name}> CreateAsync()' " +
        "(parameterless, non-generic). Non-conforming signatures fail registration.");
    }

    return methodInfo;
  }

  private static async Task<T> InvokeCreateAsync<T>(MethodInfo methodInfo, CancellationToken cancellationToken)
    where T : class, IAsyncDisposable
  {
    cancellationToken.ThrowIfCancellationRequested();
    string site = methodInfo.DeclaringType?.Name ?? "session fixture";
    object? invoked;
    try
    {
      invoked = methodInfo.Invoke(null, null);
    }
    catch (TargetInvocationException targetInvocationException) when (targetInvocationException.InnerException is not null)
    {
      throw FailureMark.Mark(targetInvocationException.InnerException, FailureMark.FixtureCreation);
    }

    if (invoked is not Task task)
    {
      throw FailureMark.Mark(
        new InvalidOperationException(
          $"CreateAsync on '{methodInfo.DeclaringType?.FullName}' did not return a Task."),
        FailureMark.FixtureCreation);
    }

    if (task is not Task<T> typed)
    {
      throw FailureMark.Mark(
        new InvalidOperationException(
          $"CreateAsync on '{methodInfo.DeclaringType?.FullName}' did not return Task<{typeof(T).Name}>."),
        FailureMark.FixtureCreation);
    }

    try
    {
      TestRunner.WaitKind waitKind = await TestRunner.WaitForCompletionAsync(
        typed,
        TestRunner.CurrentHookTimeoutMilliseconds,
        cancellationToken,
        disposeAbandonedResult: true).ConfigureAwait(false);
      if (waitKind == TestRunner.WaitKind.Cancelled)
      {
        throw new OperationCanceledException(cancellationToken);
      }

      if (waitKind == TestRunner.WaitKind.TimedOut)
      {
        int milliseconds = TestRunner.CurrentHookTimeoutMilliseconds ?? 0;
        throw FailureMark.Mark(
          new TimeoutException(TestRunner.TimeoutAfter(milliseconds, $"session fixture '{site}' CreateAsync")),
          FailureMark.FixtureCreationTimeout);
      }
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
      throw;
    }
    catch (Exception exception) when (FailureMark.Is(exception, FailureMark.FixtureCreationTimeout))
    {
      throw;
    }
    catch (Exception exception) when (FailureMark.Is(exception, FailureMark.FixtureCreation))
    {
      throw;
    }
    catch (Exception exception)
    {
      throw FailureMark.Mark(exception, FailureMark.FixtureCreation);
    }

    T? result = await typed.ConfigureAwait(false);
    if (result is null)
    {
      throw FailureMark.Mark(
        new InvalidOperationException(
          $"CreateAsync on '{methodInfo.DeclaringType?.FullName}' returned a null fixture instance."),
        FailureMark.FixtureCreation);
    }

    return result;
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
