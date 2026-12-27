namespace TimeWarp.Jaribu;

#region Purpose
// Runs one test method: skip, per-test Setup, body, timeout, cancellation, and CleanUp.
#endregion

#region Design
// The caller token stops the wait. The test method stays parameterless, so a
// method that blocks inside Task.Delay without the token is left running and
// the node is Cancelled. Timeout stays Timeout unless the caller token has
// also fired, in which case Cancelled wins. A method TimeoutAttribute limits
// the body. TestRunner.Skip in the body yields Skipped with the reason and no
// exception on the node. Other body exceptions and Setup exceptions (including
// a skip) are Failed, sync or async.
// Reflection failures that prevent Invoke of the body or of Setup
// are Error. A bad Setup or CleanUp signature is Error before the body.
// A rejected Jaribu attribute is Error before Setup. The message names it.
// Fixture creation failures are Error, and a fixture create timeout
// is Timeout.
// The completed node keeps the parameter array passed to Invoke.
// CleanUp still runs after a body outcome. A CleanUp interrupted by the same
// token does not rewrite a failing body, and a passing or skipped body becomes Cancelled.
// CleanUp may overlap a body that is still running after the wait was cancelled.
// That abandoned body task is observed.
// The caller opens the jaribu.test span. Setup and CleanUp open child hook spans.

// A nested runner shares this scope. Restoring the previous flag keeps the outer body recording.
// Attribute reads are runner bookkeeping. They must not become the implied claim.
// This await is the runner, not the test. Ignore that one frame.
#endregion

public static partial class TestRunner
{
  public static Task<TestNodeInfo> RunSingleTestAsync(
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] Type testClass,
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] MethodInfo method,
    object?[]? parameters = null,
    int? inputOrdinal = null,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(testClass);
    ArgumentNullException.ThrowIfNull(method);
    return RunSingleObservedAsync(
      testClass,
      method,
      parameters,
      inputOrdinal,
      cancellationToken);
  }

  private static async Task<TestNodeInfo> RunSingleObservedAsync(
    Type type,
    MethodInfo methodInfo,
    object?[]? parameters,
    int? inputOrdinal,
    CancellationToken cancellationToken)
  {
    if (parameters is { Length: > 0 })
    {
      parameters = [.. parameters];
    }

    JaribuTelemetry.EnterRun();
    try
    {
      if (JaribuAttributeRead.TryRejectClass(type, out JaribuAttributeRead.Rejection classRejection))
      {
        return RejectedSingle(type, methodInfo, classRejection);
      }

      if (JaribuAttributeRead.TryRejectMethod(methodInfo, out JaribuAttributeRead.Rejection methodRejection))
      {
        return RejectedSingle(type, methodInfo, methodRejection);
      }

      ClassMetadata classMetadata = GetClassMetadata(type);
      HookResolveResult setupHookResolveResult = classMetadata.SetupHookResolveResult;
      HookResolveResult cleanUpHookResolveResult = classMetadata.CleanUpHookResolveResult;
      Exception? exception = setupHookResolveResult.ValidationErrorException ?? cleanUpHookResolveResult.ValidationErrorException;
      if (exception is not null)
      {
        TestNodeInfo failedTestNodeInfo = SignatureFailureNode(
          type,
          methodInfo,
          parameters,
          inputOrdinal,
          exception,
          cancellationToken);
        using Activity? failedSpanActivity = JaribuTelemetry.StartTest(
          type,
          methodInfo,
          parameters,
          inputOrdinal);
        JaribuTelemetry.Complete(failedSpanActivity, failedTestNodeInfo.State, failedTestNodeInfo.Exception);
        return failedTestNodeInfo;
      }

      using Activity? activity = JaribuTelemetry.StartTest(type, methodInfo, parameters, inputOrdinal);
      TestNodeInfo testNodeInfo = await RunPreparedTestAsync(
        type,
        methodInfo,
        parameters,
        inputOrdinal,
        setupHookResolveResult.MethodInfo,
        cleanUpHookResolveResult.MethodInfo,
        DateTimeOffset.UtcNow,
        cancellationToken).ConfigureAwait(false);
      JaribuTelemetry.Complete(activity, testNodeInfo.State, testNodeInfo.Exception);
      return testNodeInfo;
    }
    finally
    {
      JaribuTelemetry.ExitRun();
    }
  }

  private static TestNodeInfo RejectedSingle(
    Type type,
    MethodInfo methodInfo,
    JaribuAttributeRead.Rejection rejection)
  {
    TestNodeInfo testNodeInfo = AttributeRejectionNode(type, methodInfo, rejection);
    using Activity? activity = JaribuTelemetry.StartTest(type, methodInfo, parameters: null, inputOrdinal: null);
    JaribuTelemetry.Complete(activity, TestNodeState.Error, rejection.Exception);
    return testNodeInfo;
  }

  private static async Task<TestNodeInfo> RunPreparedTestAsync(
    Type type,
    MethodInfo currentMethodInfo,
    object?[]? parameters,
    int? inputOrdinal,
    MethodInfo? setupMethodInfo,
    MethodInfo? cleanUpMethodInfo,
    DateTimeOffset startedAt,
    CancellationToken cancellationToken)
  {
    using CancellationScope cancellationScope = new(cancellationToken);
    using HookTimeoutScope hookTimeoutScope = new(type);
    parameters ??= [];

    string testNodeUid = TestCaseIdentity.CaseUid(type, currentMethodInfo, inputOrdinal, parameters);
    string displayName = TestCaseIdentity.FormatReportedName(type, currentMethodInfo, parameters);

    Stopwatch stopwatch = Stopwatch.StartNew();

    TestNodeInfo Complete(
      TestNodeState testNodeState,
      TimeSpan? duration,
      Exception? exception,
      string? message)
    {
      DateTimeOffset? endedAt = duration is TimeSpan span ? startedAt + span : null;
      return new TestNodeInfo(
        testNodeUid,
        displayName,
        testNodeState,
        duration,
        exception,
        message,
        parameters.Length > 0 ? parameters : null,
        currentMethodInfo,
        StartTime: startedAt,
        EndTime: endedAt);
    }

    if (cancellationToken.IsCancellationRequested)
    {
      stopwatch.Stop();
      return CancelledNode(Complete, stopwatch.Elapsed, cancellationToken);
    }

    SkipAttribute? skipAttribute = GetMethodMetadata(currentMethodInfo).CurrentSkipAttribute;
    if (skipAttribute is not null)
    {
      stopwatch.Stop();
      return Complete(TestNodeState.Skipped, stopwatch.Elapsed, exception: null, skipAttribute.Reason);
    }

    InvocationOutcome setupInvocationOutcome = await InvokeHookAsync(setupMethodInfo, cancellationToken)
      .ConfigureAwait(false);
    if (setupInvocationOutcome.InvocationKind != InvocationKind.Completed)
    {
      return Finish(setupInvocationOutcome);
    }

    InvocationOutcome bodyInvocationOutcome = await InvokeAsync(
      currentMethodInfo, parameters, GetMethodMetadata(currentMethodInfo).CurrentTimeoutAttribute?.Milliseconds,
      InvocationSite.Body, cancellationToken).ConfigureAwait(false);
    TestNodeInfo testNodeInfo = Finish(bodyInvocationOutcome);
    InvocationOutcome cleanupInvocationOutcome = await InvokeHookAsync(cleanUpMethodInfo, cancellationToken)
      .ConfigureAwait(false);
    if (cleanupInvocationOutcome.InvocationKind == InvocationKind.Cancelled)
    {
      return testNodeInfo.State is TestNodeState.Passed or TestNodeState.Skipped
        ? CancelledNode(Complete, stopwatch.Elapsed, cancellationToken)
        : testNodeInfo;
    }

    return cleanupInvocationOutcome.Exception is null
      ? testNodeInfo
      : FoldCleanupFailure(testNodeInfo, cleanupInvocationOutcome);

    TestNodeInfo Finish(InvocationOutcome invocationOutcome)
    {
      stopwatch.Stop();
      Exception? exception = invocationOutcome.Exception;
      if (invocationOutcome.InvocationKind == InvocationKind.Cancelled)
      {
        return CancelledNode(Complete, stopwatch.Elapsed, cancellationToken, exception);
      }

      string? message = exception is null || invocationOutcome.InvocationKind == InvocationKind.TimedOut
        ? exception?.Message
        : $"{exception.GetType().Name}: {exception.Message}";
      return Complete(invocationOutcome.TestNodeState, stopwatch.Elapsed, exception, invocationOutcome.SkipReason ?? message);
    }
  }

  private static TestNodeInfo SignatureFailureNode(
    Type type,
    MethodInfo methodInfo,
    object?[]? parameters,
    int? inputOrdinal,
    Exception exception,
    CancellationToken cancellationToken)
  {
    parameters ??= [];
    string testNodeUid = TestCaseIdentity.CaseUid(type, methodInfo, inputOrdinal, parameters);
    string displayName = TestCaseIdentity.FormatReportedName(type, methodInfo, parameters);
    IReadOnlyList<object?>? reportedParameters = parameters.Length > 0 ? parameters : null;
    DateTimeOffset stamp = DateTimeOffset.UtcNow;
    if (cancellationToken.IsCancellationRequested)
    {
      return new TestNodeInfo(
        testNodeUid,
        displayName,
        TestNodeState.Cancelled,
        TimeSpan.Zero,
        new OperationCanceledException("Cancelled", cancellationToken),
        "Cancelled",
        reportedParameters,
        methodInfo,
        StartTime: stamp,
        EndTime: stamp);
    }

    return new TestNodeInfo(
      testNodeUid,
      displayName,
      TestNodeState.Error,
      TimeSpan.Zero,
      exception,
      $"{exception.GetType().Name}: {exception.Message}",
      reportedParameters,
      methodInfo,
      StartTime: stamp,
      EndTime: stamp);
  }

  private static TestNodeInfo CancelledNode(
    Func<TestNodeState, TimeSpan?, Exception?, string?, TestNodeInfo> complete,
    TimeSpan elapsed,
    CancellationToken cancellationToken,
    Exception? exception = null)
  {
    return complete(
      TestNodeState.Cancelled,
      elapsed,
      exception ?? new OperationCanceledException("Cancelled", cancellationToken),
      "Cancelled");
  }
}
