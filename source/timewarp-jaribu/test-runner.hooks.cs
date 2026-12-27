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
// class before any body runs.
// Each resolved hook opens a jaribu.hook span. Synthetic diagnostics use
// the resolved MethodInfo when one exists.
// Walk from the registered test class toward object; first type that declares
// the name wins (most-derived preference). Overloads on that type are errors.
#endregion

public static partial class TestRunner
{
  private static async Task<InvocationOutcome> InvokeHookAsync(
    MethodInfo? methodInfo, CancellationToken cancellationToken)
  {
    if (methodInfo is null)
    {
      return new(InvocationKind.Completed);
    }

    using Activity? activity = JaribuTelemetry.StartHook(methodInfo.Name);
    InvocationOutcome invocationOutcome = await InvokeAsync(
      methodInfo, null, CurrentHookTimeoutMilliseconds, InvocationSite.Hook, cancellationToken).ConfigureAwait(false);
    JaribuTelemetry.Complete(activity, invocationOutcome.TestNodeState, invocationOutcome.Exception);
    return invocationOutcome;
  }

  private static TestNodeInfo FoldCleanupFailure(TestNodeInfo testNodeInfo, InvocationOutcome invocationOutcome)
  {
    Exception cleanupException = invocationOutcome.Exception!;
    string cleanupText = $"{cleanupException.GetType().Name}: {cleanupException.Message}";
    if (testNodeInfo.State is TestNodeState.Passed or TestNodeState.Skipped)
    {
      return testNodeInfo with
      {
        State = invocationOutcome.TestNodeState,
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
    string? uid = null)
  {
    string nodeUid = uid ?? $"{type.FullName}.{hookName}";
    string nodeMessage = message ?? $"{exception.GetType().Name}: {exception.Message}";
    DateTimeOffset stamp = DateTimeOffset.UtcNow;
    TestNodeInfo testNodeInfo = new(
      nodeUid,
      hookName,
      testNodeState,
      TimeSpan.Zero,
      Exception: exception,
      Message: nodeMessage,
      Parameters: null,
      Method: methodInfo,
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
    public InvocationOutcome SetupInvocationOutcome { get; set; }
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
    classOnceState.SetupInvocationOutcome = await InvokeHookAsync(
      classOnceState.SetupOnceMethodInfo, cancellationToken).ConfigureAwait(false);
    return classOnceState.SetupInvocationOutcome.InvocationKind == InvocationKind.Cancelled;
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
