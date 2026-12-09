namespace TimeWarp.Jaribu;

#region Purpose
// Hook and fixture timeout policy, and the clock that schedules every timeout.
#endregion

#region Design
// Method TimeoutAttribute limits that test body only. Class TimeoutAttribute
// limits Setup, CleanUp, SetupOnce, CleanUpOnce, and session fixture creation
// for the class run. DefaultHookTimeout fills in when the class has no attribute.
// Neither default is implicit: a missing class attribute and a null default
// leave hooks unbounded, because session fixtures include hosts that outlast
// a short unit-test budget. DefaultHookTimeout rejects spans under one
// millisecond so the count cannot truncate to zero.
//
// The active class budget is ambient so SessionFixture.GetAsync can read it
// without a new argument. TimeProvider is process-wide so a test can replace
// the clock. Failure marks travel on the exception instance so fixture
// creation stays Error, and a fixture create timeout stays Timeout, without
// a public exception type.
#endregion

public static partial class TestRunner
{
  private static TimeProvider ClockTimeProvider = TimeProvider.System;
  private static TimeSpan? HookTimeoutDefault;
  private static readonly AsyncLocal<int?> AmbientHookTimeoutMillisecondsAsyncLocal = new();

  public static TimeProvider TimeProvider
  {
    get => ClockTimeProvider;
    set
    {
      ArgumentNullException.ThrowIfNull(value);
      ClockTimeProvider = value;
    }
  }

  public static TimeSpan? DefaultHookTimeout
  {
    get => HookTimeoutDefault;
    set
    {
      if (value is TimeSpan timeout &&
          (timeout.TotalMilliseconds < 1d || timeout.TotalMilliseconds > int.MaxValue))
      {
        throw new ArgumentOutOfRangeException(
          nameof(value),
          value,
          "Hook timeout must be at least one millisecond and fit in a millisecond count.");
      }

      HookTimeoutDefault = value;
    }
  }

  internal static int? CurrentHookTimeoutMilliseconds => AmbientHookTimeoutMillisecondsAsyncLocal.Value;

  internal struct HookTimeoutScope : IDisposable
  {
    private readonly int? Previous;
    private bool Disposed;

    public HookTimeoutScope(Type type)
    {
      ArgumentNullException.ThrowIfNull(type);
      Previous = AmbientHookTimeoutMillisecondsAsyncLocal.Value;
      AmbientHookTimeoutMillisecondsAsyncLocal.Value = ResolveHookTimeoutMilliseconds(type);
    }

    public void Dispose()
    {
      if (Disposed)
      {
        return;
      }

      Disposed = true;
      AmbientHookTimeoutMillisecondsAsyncLocal.Value = Previous;
    }
  }

  internal static int? ResolveHookTimeoutMilliseconds(Type type)
  {
    ArgumentNullException.ThrowIfNull(type);
    TimeoutAttribute? timeoutAttribute = GetClassMetadata(type).CurrentTimeoutAttribute;
    if (timeoutAttribute is not null)
    {
      return timeoutAttribute.Milliseconds;
    }

    if (HookTimeoutDefault is not TimeSpan timeout)
    {
      return null;
    }

    return checked((int)timeout.TotalMilliseconds);
  }

  internal static string TimeoutAfter(int milliseconds, string site)
    => $"Timeout after {milliseconds}ms in {site}";
}

internal static class FailureMark
{
  private const string KindKey = "TimeWarp.Jaribu.FailureKind";

  internal const string FixtureCreation = "fixture-creation";
  internal const string FixtureCreationTimeout = "fixture-creation-timeout";
  internal const string HookTimeout = "hook-timeout";

  internal static Exception Mark(Exception exception, string kind)
  {
    ArgumentNullException.ThrowIfNull(exception);
    exception.Data[KindKey] = kind;
    return exception;
  }

  internal static bool Is(Exception exception, string kind)
  {
    ArgumentNullException.ThrowIfNull(exception);
    return exception.Data.Contains(KindKey) && Equals(exception.Data[KindKey], kind);
  }

  internal static TestNodeState StateFor(Exception exception, TestNodeState testNodeState)
  {
    if (Is(exception, HookTimeout) || Is(exception, FixtureCreationTimeout))
    {
      return TestNodeState.Timeout;
    }

    if (Is(exception, FixtureCreation))
    {
      return TestNodeState.Error;
    }

    return testNodeState;
  }
}
