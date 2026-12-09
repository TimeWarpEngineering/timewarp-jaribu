namespace TimeWarp.Jaribu;

#region Purpose
// Resolves and invokes per-test Setup/CleanUp and class-scoped SetupOnce/CleanUpOnce.
#endregion

#region Design
// Hook methods stay parameterless. The runner stops waiting when the caller token fires.
// A cancellation during SetupOnce still pairs with CleanUpOnce once SetupOnce has been
// entered. Cancellation is not stored as a hook failure. CleanUp and CleanUpOnce may
// overlap a cancelled body or SetupOnce that is still running. Abandoned hook tasks are
// observed. Hook waits use the class TimeoutAttribute or DefaultHookTimeout. Setup,
// CleanUp, SetupOnce, and CleanUpOnce are cached per class. A near-miss hook fails the
// class before any body runs. A throw from Invoke is an invoke failure, and a fault from
// the Setup task is a body failure. A CleanUpOnce that throws before it returns a task
// is rethrown here. The class run traces that throw once the caller token has fired, and
// reports it as a synthetic node otherwise. A near-miss node is given the MethodInfo the
// diagnostic already holds. NoTests and HookSignature do not look a method up by those names.
// Setup, CleanUp, SetupOnce, and CleanUpOnce each open a jaribu.hook span. A faulted
// once-hook completes that span as failed or cancelled, then the exception leaves.

// Walk from the registered test class toward object; first type that declares
// the name wins (most-derived preference). Overloads on that type are errors.
#endregion

public static partial class TestRunner
{
  private readonly record struct CleanupOutcome(Exception? FailureException, bool Cancelled);

  private readonly record struct SetupStart(Task? Task, Activity? Activity);

  private static SetupStart StartSetup(MethodInfo? methodInfo, CancellationToken cancellationToken)
  {
    if (methodInfo is null)
    {
      return new SetupStart(null, null);
    }

    Activity? activity = JaribuTelemetry.StartHook(JaribuTelemetry.HookSetup);
    try
    {
      if (methodInfo.Invoke(null, null) is not Task task)
      {
        throw new InvalidOperationException(
          $"Method '{methodInfo.DeclaringType?.FullName}.{methodInfo.Name}' did not return Task.");
      }

      return new SetupStart(task, activity);
    }
    catch (Exception exception)
    {
      TestNodeState testNodeState = cancellationToken.IsCancellationRequested
        ? TestNodeState.Cancelled
        : TestNodeState.Error;
      JaribuTelemetry.Complete(activity, testNodeState, exception);
      activity?.Dispose();
      throw;
    }
  }

  private static async Task<WaitKind> InvokeCleanupForType(
    Type type,
    MethodInfo? methodInfo,
    CancellationToken cancellationToken)
  {
    if (methodInfo is null)
    {
      return WaitKind.Completed;
    }

    if (methodInfo.Invoke(null, null) is not Task task)
    {
      throw new InvalidOperationException(
        $"Method '{methodInfo.DeclaringType?.FullName}.{methodInfo.Name}' did not return Task.");
    }

    return await WaitForCompletionAsync(
      task,
      ResolveHookTimeoutMilliseconds(type),
      cancellationToken).ConfigureAwait(false);
  }

  private static async Task<CleanupOutcome> InvokeCleanupIsolatedAsync(
    Type type,
    MethodInfo? methodInfo,
    CancellationToken cancellationToken)
  {
    using Activity? activity = methodInfo is null
      ? null
      : JaribuTelemetry.StartHook(JaribuTelemetry.HookCleanUp);
    try
    {
      WaitKind waitKind = await InvokeCleanupForType(type, methodInfo, cancellationToken)
        .ConfigureAwait(false);
      if (waitKind == WaitKind.TimedOut)
      {
        int milliseconds = ResolveHookTimeoutMilliseconds(type) ?? 0;
        Exception exception = FailureMark.Mark(
          new TimeoutException(TimeoutAfter(milliseconds, "CleanUp")),
          FailureMark.HookTimeout);
        JaribuTelemetry.Complete(activity, TestNodeState.Timeout, exception);
        return new CleanupOutcome(exception, Cancelled: false);
      }

      JaribuTelemetry.Complete(
        activity,
        waitKind == WaitKind.Cancelled ? TestNodeState.Cancelled : TestNodeState.Passed,
        exception: null);
      return new CleanupOutcome(FailureException: null, Cancelled: waitKind == WaitKind.Cancelled);
    }
    catch (TargetInvocationException targetInvocationException) when (targetInvocationException.InnerException is not null)
    {
      if (cancellationToken.IsCancellationRequested)
      {
        JaribuTelemetry.Complete(activity, TestNodeState.Cancelled, targetInvocationException.InnerException);
        return new CleanupOutcome(FailureException: null, Cancelled: true);
      }

      JaribuTelemetry.Complete(activity, TestNodeState.Failed, targetInvocationException.InnerException);
      return new CleanupOutcome(targetInvocationException.InnerException, Cancelled: false);
    }
#pragma warning disable CA1031 // Cleanup failure is data for the node, not a crash
    catch (Exception exception)
#pragma warning restore CA1031
    {
      if (cancellationToken.IsCancellationRequested)
      {
        JaribuTelemetry.Complete(activity, TestNodeState.Cancelled, exception);
        return new CleanupOutcome(FailureException: null, Cancelled: true);
      }

      JaribuTelemetry.Complete(activity, TestNodeState.Failed, exception);
      return new CleanupOutcome(exception, Cancelled: false);
    }
  }

  private static TestNodeInfo FoldCleanupFailure(TestNodeInfo testNodeInfo, Exception cleanupException)
  {
    string cleanupText = $"{cleanupException.GetType().Name}: {cleanupException.Message}";
    if (testNodeInfo.State is TestNodeState.Passed &&
        FailureMark.Is(cleanupException, FailureMark.HookTimeout))
    {
      return testNodeInfo with
      {
        State = TestNodeState.Timeout,
        Exception = cleanupException,
        Message = $"CleanUp {cleanupText}"
      };
    }

    if (testNodeInfo.State is TestNodeState.Passed)
    {
      return testNodeInfo with
      {
        State = TestNodeState.Error,
        Exception = cleanupException,
        Message = $"CleanUp {cleanupText}"
      };
    }

    string bodyText = testNodeInfo.Message ?? testNodeInfo.Exception?.Message ?? testNodeInfo.State.ToString();
    return testNodeInfo with
    {
      Message = $"{bodyText}; CleanUp {cleanupText}"
    };
  }

  private static async Task<Exception?> TryEndOwnedSessionAsync(
    long clearEpoch,
    CancellationToken cancellationToken)
  {
    try
    {
      await SessionFixture.EndRunLeaseAsync(clearEpoch, cancellationToken).ConfigureAwait(false);
      return null;
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
      return null;
    }
#pragma warning disable CA1031 // Host boundary: dispose failure becomes a failed node
    catch (Exception exception)
#pragma warning restore CA1031
    {
      return exception;
    }
  }

  private static async Task EndOwnedSessionWithoutMaskingAsync(
    long clearEpoch,
    ITestResultSink testResultSink,
    CancellationToken cancellationToken)
  {
    try
    {
      await SessionFixture.EndRunLeaseAsync(clearEpoch, cancellationToken).ConfigureAwait(false);
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
    }
#pragma warning disable CA1031 // Host boundary: do not replace an in-flight exception
    catch (Exception exception)
#pragma warning restore CA1031
    {
      string message = $"✗ Session fixture dispose failed: {exception.Message}";
      if (testResultSink is TerminalSink terminalSink)
      {
        terminalSink.WriteDiagnostic(message);
      }
      else
      {
        Trace.TraceError(message);
      }
    }
  }

  private static async Task EmitSyntheticHookFailureAsync(
    Type type,
    string hookName,
    Exception exception,
    ITestResultSink testResultSink,
    List<TestNodeInfo> results,
    string? message = null,
    TestNodeState testNodeState = TestNodeState.Failed,
    MethodInfo? methodInfo = null,
    bool lookupMethod = true,
    string? uid = null)
  {
    string nodeUid = uid ?? $"{type.FullName}.{hookName}";
    string nodeMessage = message ?? $"{exception.GetType().Name}: {exception.Message}";
    MethodInfo? hookMethodInfo = lookupMethod
      ? type.GetMethod(hookName, BindingFlags.Public | BindingFlags.Static)
      : methodInfo;
    DateTimeOffset stamp = DateTimeOffset.UtcNow;
    TestNodeInfo testNodeInfo = new(
      nodeUid,
      hookName,
      testNodeState,
      TimeSpan.Zero,
      Exception: exception,
      Message: nodeMessage,
      Parameters: null,
      Method: hookMethodInfo,
      StartTime: stamp,
      EndTime: stamp
    );
    await testResultSink.OnTestStartedAsync(testNodeInfo).ConfigureAwait(false);
    await testResultSink.OnTestCompletedAsync(testNodeInfo).ConfigureAwait(false);
    results.Add(testNodeInfo);
  }

  private sealed class ClassOnceState
  {
    public MethodInfo? SetupOnceMethodInfo { get; init; }
    public MethodInfo? CleanUpOnceMethodInfo { get; init; }
    public bool SetupOnceInvoked { get; set; }
    public Exception? Exception { get; set; }
  }

  internal readonly record struct HookResolveResult(MethodInfo? MethodInfo, Exception? ValidationErrorException);

  private static HookResolveResult ResolveHook(Type type, string name)
  {
    const BindingFlags bindingFlags =
      BindingFlags.Public |
      BindingFlags.NonPublic |
      BindingFlags.Static |
      BindingFlags.Instance |
      BindingFlags.DeclaredOnly;

    Type? currentType = type;
    while (currentType is not null && currentType != typeof(object))
    {
      List<MethodInfo> candidates = [];
      foreach (MethodInfo methodInfo in currentType.GetMethods(bindingFlags))
      {
        if (methodInfo.Name == name)
        {
          candidates.Add(methodInfo);
        }
      }

      if (candidates.Count > 1)
      {
        return new HookResolveResult(
          MethodInfo: null,
          ValidationErrorException: new InvalidOperationException(
            $"Type '{currentType.FullName}' has multiple methods named '{name}'. " +
            "Lifecycle hooks must have exactly one method."));
      }

      if (candidates.Count == 1)
      {
        MethodInfo methodInfo = candidates[0];
        if (!IsValidHookSignature(methodInfo))
        {
          return new HookResolveResult(
            MethodInfo: null,
            ValidationErrorException: new InvalidOperationException(
              $"Type '{currentType.FullName}' method '{name}' must be 'public static Task {name}()' " +
              "(parameterless, non-generic). Non-conforming signatures fail the class."));
        }

        return new HookResolveResult(MethodInfo: methodInfo, ValidationErrorException: null);
      }

      currentType = currentType.BaseType;
    }

    return new HookResolveResult(MethodInfo: null, ValidationErrorException: null);
  }

  private static bool IsValidHookSignature(MethodInfo methodInfo)
  {
    return methodInfo.IsPublic && methodInfo.IsStatic &&
      methodInfo.ReturnType == typeof(Task) &&
      !methodInfo.IsGenericMethodDefinition &&
      methodInfo.GetParameters().Length == 0;
  }

  private static async Task<WaitKind> InvokeOnceHookAsync(MethodInfo methodInfo, CancellationToken cancellationToken)
  {
    using Activity? activity = JaribuTelemetry.StartHook(methodInfo.Name);
    object? result;
    try
    {
      result = methodInfo.Invoke(null, null);
    }
    catch (TargetInvocationException targetInvocationException) when (targetInvocationException.InnerException is not null)
    {
      JaribuTelemetry.Complete(activity, TestNodeState.Failed, targetInvocationException.InnerException);
      ExceptionDispatchInfo.Capture(targetInvocationException.InnerException).Throw();
      throw;
    }

    if (result is not Task task)
    {
      JaribuTelemetry.Complete(activity, TestNodeState.Passed, exception: null);
      return WaitKind.Completed;
    }

    try
    {
      WaitKind waitKind = await WaitForCompletionAsync(
        task, CurrentHookTimeoutMilliseconds, cancellationToken).ConfigureAwait(false);
      TestNodeState testNodeState = waitKind switch
      {
        WaitKind.TimedOut => TestNodeState.Timeout,
        WaitKind.Cancelled => TestNodeState.Cancelled,
        _ => TestNodeState.Passed
      };
      JaribuTelemetry.Complete(activity, testNodeState, exception: null);
      return waitKind;
    }
    catch (Exception exception)
    {
      JaribuTelemetry.Complete(activity, cancellationToken.IsCancellationRequested ? TestNodeState.Cancelled : TestNodeState.Failed, exception);
      throw;
    }
  }

  private static async Task<bool> EnsureSetupOnceAsync(ClassOnceState classOnceState, CancellationToken cancellationToken)
  {
    if (classOnceState.SetupOnceInvoked || classOnceState.SetupOnceMethodInfo is null)
    {
      return cancellationToken.IsCancellationRequested;
    }

    if (cancellationToken.IsCancellationRequested)
    {
      return true;
    }

    classOnceState.SetupOnceInvoked = true;
    try
    {
      WaitKind waitKind = await InvokeOnceHookAsync(classOnceState.SetupOnceMethodInfo, cancellationToken).ConfigureAwait(false);
      if (waitKind == WaitKind.TimedOut)
      {
        int milliseconds = CurrentHookTimeoutMilliseconds ?? 0;
        classOnceState.Exception = FailureMark.Mark(
          new TimeoutException(TimeoutAfter(milliseconds, "SetupOnce")),
          FailureMark.HookTimeout);
        return false;
      }

      return waitKind == WaitKind.Cancelled;
    }
    catch (Exception) when (cancellationToken.IsCancellationRequested)
    {
      return true;
    }
    catch (Exception exception)
    {
      classOnceState.Exception = exception;
      return false;
    }
  }

  private static async Task ReportCasesFailedDueToHookAsync(
    Type type,
    IReadOnlyList<ReportedTestCase> cases,
    Exception hookException,
    TestNodeState testNodeState,
    ITestResultSink testResultSink,
    List<TestNodeInfo> results)
  {
    string message = $"{hookException.GetType().Name}: {hookException.Message}";
    DateTimeOffset stamp = DateTimeOffset.UtcNow;
    foreach (ReportedTestCase reportedTestCase in cases)
    {
      TestNodeInfo testNodeInfo = new(
        reportedTestCase.Uid,
        reportedTestCase.DisplayName,
        testNodeState,
        TimeSpan.Zero,
        Exception: hookException,
        Message: message,
        Parameters: reportedTestCase.Parameters,
        Method: reportedTestCase.Method,
        StartTime: stamp,
        EndTime: stamp);
      using Activity? activity = JaribuTelemetry.StartTest(
        type,
        reportedTestCase.Method,
        reportedTestCase.Parameters,
        reportedTestCase.InputOrdinal);
      JaribuTelemetry.Complete(activity, testNodeState, hookException);
      JaribuDurations.Record(type, reportedTestCase, testNodeState, TimeSpan.Zero);
      await testResultSink.OnTestStartedAsync(testNodeInfo).ConfigureAwait(false);
      await testResultSink.OnTestCompletedAsync(testNodeInfo).ConfigureAwait(false);
      results.Add(testNodeInfo);
    }
  }
}
