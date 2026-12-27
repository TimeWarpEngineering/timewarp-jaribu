namespace TimeWarp.Jaribu;

#region Purpose
// Executes a planned case or reports a completed node through the sink.
#endregion

#region Design
// Setup and CleanUp are the methods resolved once for the class. This file
// does not resolve them again. SetupOnce still runs lazily on the first row
// that actually executes. [Skip] goes through
// TestFilter.SkippedNode, one method-level node, before that hook.
// A Jaribu attribute constructor that throws is an Error node for the method.
// The message names the attribute. That Error wins over a method tag miss.
// Sibling methods still run.
// Each case opens a jaribu.test span before the sink start event, so a listener
// can attach a source file while the span is current. Skip and attribute
// rejection open that span too. The body, Setup, and CleanUp run under it.
// The same completion writes one durations record. A skip stores no duration.

// Lazy class-scoped SetupOnce immediately before first real execution path
#endregion

public static partial class TestRunner
{
  private static async Task<TestNodeInfo> ExecuteCaseAsync(
    Type type,
    ReportedTestCase reportedTestCase,
    ITestResultSink testResultSink,
    ClassOnceState classOnceState,
    ClassMetadata classMetadata,
    TautologyOptions tautologyOptions,
    CancellationToken cancellationToken)
  {
    if (classOnceState.SetupInvocationOutcome.InvocationKind == InvocationKind.Cancelled ||
        await EnsureSetupOnceAsync(classOnceState, cancellationToken).ConfigureAwait(false))
    {
      OperationCanceledException operationCanceledException = new("Cancelled during SetupOnce", cancellationToken);
      return await ReportCaseAsync(
        type, reportedTestCase, HookFailureNode(reportedTestCase, operationCanceledException, TestNodeState.Cancelled), testResultSink);
    }

    if (classOnceState.SetupInvocationOutcome.Exception is Exception setupException)
    {
      return await ReportCaseAsync(
        type, reportedTestCase, HookFailureNode(reportedTestCase, setupException, classOnceState.SetupInvocationOutcome.TestNodeState), testResultSink);
    }

    MethodInfo currentMethodInfo = reportedTestCase.Method;
    using Activity? activity = JaribuTelemetry.StartTest(
      type,
      currentMethodInfo,
      reportedTestCase.Parameters,
      reportedTestCase.InputOrdinal);
    DateTimeOffset startedAt = DateTimeOffset.UtcNow;
    TestNodeInfo inProgressNodeTestNodeInfo = new(
      reportedTestCase.Uid,
      reportedTestCase.DisplayName,
      TestNodeState.InProgress,
      Parameters: reportedTestCase.Parameters,
      Method: currentMethodInfo,
      StartTime: startedAt);

    await testResultSink.OnTestStartedAsync(inProgressNodeTestNodeInfo);

    TestNodeInfo resultTestNodeInfo = await RunObservedTestAsync(
      type,
      currentMethodInfo,
      reportedTestCase.ToParameterArray(),
      reportedTestCase.InputOrdinal,
      classMetadata.SetupHookResolveResult.MethodInfo,
      classMetadata.CleanUpHookResolveResult.MethodInfo,
      startedAt,
      tautologyOptions,
      cancellationToken);
    JaribuTelemetry.Complete(activity, resultTestNodeInfo.State, resultTestNodeInfo.Exception);
    JaribuDurations.Record(
      type,
      currentMethodInfo,
      reportedTestCase.InputOrdinal,
      reportedTestCase.Parameters,
      resultTestNodeInfo.State,
      resultTestNodeInfo.Duration);

    await testResultSink.OnTestCompletedAsync(resultTestNodeInfo);
    return resultTestNodeInfo;
  }

  private static async Task<TestNodeInfo> ReportCaseAsync(
    Type type,
    ReportedTestCase reportedTestCase,
    TestNodeInfo testNodeInfo,
    ITestResultSink testResultSink)
  {
    using Activity? activity = JaribuTelemetry.StartTest(
      type,
      reportedTestCase.Method,
      reportedTestCase.Parameters,
      reportedTestCase.InputOrdinal);
    JaribuTelemetry.Complete(activity, testNodeInfo.State, testNodeInfo.Exception);
    JaribuDurations.Record(
      type, reportedTestCase, testNodeInfo.State, testNodeInfo.State == TestNodeState.Skipped ? null : TimeSpan.Zero);
    await testResultSink.OnTestStartedAsync(testNodeInfo).ConfigureAwait(false);
    await testResultSink.OnTestCompletedAsync(testNodeInfo).ConfigureAwait(false);
    return testNodeInfo;
  }

  private static Task<TestNodeInfo> RunObservedTestAsync(
    Type type,
    MethodInfo currentMethodInfo,
    object?[]? parameters,
    int? inputOrdinal,
    MethodInfo? setupMethodInfo,
    MethodInfo? cleanUpMethodInfo,
    DateTimeOffset startedAt,
    TautologyOptions tautologyOptions,
    CancellationToken cancellationToken)
  {
    Task<TestNodeInfo> RunOnce(CancellationToken attemptCancellationToken)
    {
      return RunPreparedTestAsync(
        type,
        currentMethodInfo,
        parameters,
        inputOrdinal,
        setupMethodInfo,
        cleanUpMethodInfo,
        startedAt,
        attemptCancellationToken);
    }

    return TautologyExecutor.RunAsync(RunOnce, currentMethodInfo, tautologyOptions, cancellationToken);
  }

  private static TestNodeInfo AttributeRejectionNode(
    Type type,
    MethodInfo methodInfo,
    JaribuAttributeRead.Rejection rejection)
  {
    return new TestNodeInfo(
      TestCaseIdentity.MethodUid(type, methodInfo),
      methodInfo.Name,
      TestNodeState.Error,
      TimeSpan.Zero,
      rejection.Exception,
      rejection.Message,
      Method: methodInfo);
  }
}
