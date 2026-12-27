namespace TimeWarp.Jaribu;

#region Purpose
// Invoke a test, hook, or fixture factory and classify its outcome under one budget.
#endregion

#region Design
// The runner still cannot interrupt a blocked thread. Charge synchronous work
// when Invoke returns, then arm the timer for the remaining budget only.
// GetAsync must rethrow the original exception, including on a cached failure.
// Carry fixture outcomes by exception identity within the invoking async flow.
// A caught fixture failure cannot change an unrelated exception or a later test.
// Only a test body can skip itself. A skip thrown by a hook or fixture must
// not hide a failure in setup or cleanup.
// Only the body records coverage. Its continuations capture the recording flow
// before the runner hides its own wait from the probe.
#endregion

public static partial class TestRunner
{
  [System.Diagnostics.CodeAnalysis.DoesNotReturn]
  public static void Skip(string reason) => throw new TestSkippedException(reason);

  internal enum InvocationSite
  {
    Body,
    Hook,
    Fixture
  }

  internal enum InvocationKind
  {
    Completed,
    Skipped,
    Failed,
    FixtureFailed,
    TimedOut,
    Cancelled
  }

  internal readonly record struct InvocationOutcome(
    InvocationKind InvocationKind,
    Exception? Exception = null,
    Task? Task = null,
    bool IsError = false,
    string? SkipReason = null)
  {
    internal TestNodeState TestNodeState => InvocationKind switch
    {
      InvocationKind.Completed => TestNodeState.Passed,
      InvocationKind.Skipped => TestNodeState.Skipped,
      InvocationKind.Failed => IsError ? TestNodeState.Error : TestNodeState.Failed,
      InvocationKind.FixtureFailed => TestNodeState.Error,
      InvocationKind.TimedOut => TestNodeState.Timeout,
      InvocationKind.Cancelled => TestNodeState.Cancelled,
      _ => throw new UnreachableException()
    };
  }

  private static readonly AsyncLocal<Dictionary<Exception, InvocationOutcome>?> FixtureOutcomesAsyncLocal = new();

  internal static void ThrowFixtureFailure(InvocationOutcome invocationOutcome)
  {
    Exception exception = invocationOutcome.Exception!;
    if (FixtureOutcomesAsyncLocal.Value is { } outcomes)
    {
      lock (outcomes)
      {
        outcomes[exception] = invocationOutcome;
      }
    }

    ExceptionDispatchInfo.Capture(exception).Throw();
  }

  internal static async Task<InvocationOutcome> InvokeAsync(
    MethodInfo methodInfo,
    object?[]? parameters,
    int? timeoutMilliseconds,
    InvocationSite invocationSite,
    CancellationToken cancellationToken)
  {
    bool body = invocationSite == InvocationSite.Body;
    bool fixture = invocationSite == InvocationSite.Fixture;
    bool wasRecording = TautologyProbe.IsRecording;
    Dictionary<Exception, InvocationOutcome> outcomes = [with(ReferenceEqualityComparer.Instance)];
    FixtureOutcomesAsyncLocal.Value = outcomes;
    Task? task = null;
    TimeProvider timeProvider = TimeProvider;
    try
    {
      if (body)
      {
        TautologyProbe.SetRecording(true);
      }

      long start = timeoutMilliseconds.HasValue ? timeProvider.GetTimestamp() : 0;
      task = methodInfo.Invoke(null, parameters) as Task
        ?? throw new InvalidOperationException(
          $"Method '{methodInfo.DeclaringType?.FullName}.{methodInfo.Name}' did not return Task.");
      int ignoredFrame = TautologyProbe.PushIgnoredFrame();
      try
      {
        TimeSpan? remaining = timeoutMilliseconds is int limit
          ? TimeSpan.FromMilliseconds(limit) - timeProvider.GetElapsedTime(start)
          : null;
        WaitKind waitKind = await WaitForCompletionAsync(
          task, remaining, timeProvider, cancellationToken, fixture).ConfigureAwait(false);
        if (waitKind == WaitKind.Cancelled || cancellationToken.IsCancellationRequested)
        {
          return new(InvocationKind.Cancelled, new OperationCanceledException("Cancelled", cancellationToken));
        }

        if (waitKind == WaitKind.TimedOut)
        {
          string site = fixture ? $"session fixture '{methodInfo.DeclaringType?.Name}' CreateAsync" : methodInfo.Name;
          string message = body ? $"Timeout after {timeoutMilliseconds}ms" : TimeoutAfter(timeoutMilliseconds!.Value, site);
          return new(InvocationKind.TimedOut, new TimeoutException(message));
        }

        return new(InvocationKind.Completed, Task: task);
      }
      finally
      {
        TautologyProbe.PopIgnoredFrame(ignoredFrame);
      }
    }
    catch (Exception exception)
    {
      if (cancellationToken.IsCancellationRequested)
      {
        return new(InvocationKind.Cancelled, exception);
      }

      Exception reportedException = exception is TargetInvocationException { InnerException: { } innerException }
        ? innerException : exception;
      while (reportedException is AggregateException { InnerExceptions.Count: 1 } aggregateException)
      {
        reportedException = aggregateException.InnerExceptions[0];
      }

      lock (outcomes)
      {
        if (outcomes.TryGetValue(reportedException, out InvocationOutcome invocationOutcome))
        {
          return invocationOutcome;
        }
      }

      if (body && reportedException is TestSkippedException testSkippedException)
      {
        return new(InvocationKind.Skipped, SkipReason: testSkippedException.Message);
      }

      bool invokeError = task is null && exception is not TargetInvocationException;
      return new(fixture ? InvocationKind.FixtureFailed : InvocationKind.Failed, reportedException,
        IsError: invokeError || (!body && methodInfo.Name == JaribuTelemetry.HookCleanUp));
    }
    finally
    {
      if (body)
      {
        TautologyProbe.SetRecording(wasRecording);
      }
    }
  }
}
