namespace TimeWarp.Jaribu;

#region Purpose
// Runs one discovered method through the sink, including skip, tag, and input rows.
#endregion

#region Design
// Setup and CleanUp are the methods resolved once for the class. This file
// does not resolve them again. SetupOnce still runs lazily on the first row
// that actually executes. Tag misses and [Skip] both go through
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
  private static async Task<List<TestNodeInfo>> RunTestWithSinkAsync(
    Type type,
    MethodInfo currentMethodInfo,
    ITestResultSink testResultSink,
    TagSelection tagSelection,
    ClassOnceState classOnceState,
    Func<ReportedTestCase, bool>? casePredicate,
    MethodInfo? setupMethodInfo,
    MethodInfo? cleanUpMethodInfo,
    TautologyOptions tautologyOptions,
    CancellationToken cancellationToken)
  {
    List<TestNodeInfo> results = [];
    if (cancellationToken.IsCancellationRequested)
    {
      return results;
    }

    if (JaribuAttributeRead.TryRejectMethod(currentMethodInfo, out JaribuAttributeRead.Rejection rejection))
    {
      return await ReportAttributeRejectionAsync(type, currentMethodInfo, rejection, casePredicate, testResultSink);
    }

    if (TestFilter.TagSkipReason(type, currentMethodInfo, tagSelection) is string tagReason)
    {
      ReportedTestCase reportedTestCase = TestCaseIdentity.EnumerateReportedCases(type, currentMethodInfo, tagSelection)[0];
      return await ReportSkippedAsync(type, reportedTestCase, tagReason, casePredicate, testResultSink);
    }

    SkipAttribute? skipAttribute = GetMethodMetadata(currentMethodInfo).CurrentSkipAttribute;
    if (skipAttribute is not null)
    {
      ReportedTestCase reportedTestCase = TestCaseIdentity.EnumerateReportedCases(type, currentMethodInfo, tagSelection)[0];
      return await ReportSkippedAsync(type, reportedTestCase, skipAttribute.Reason, casePredicate, testResultSink);
    }

    List<ReportedTestCase> cases = SelectCases(
      TestCaseIdentity.ExpandInputs(type, currentMethodInfo),
      casePredicate);
    if (cases.Count == 0)
    {
      return results;
    }

    bool setupCancelled = await EnsureSetupOnceAsync(classOnceState, cancellationToken).ConfigureAwait(false);
    if (setupCancelled)
    {
      await ReportCasesFailedDueToHookAsync(
        type,
        cases,
        new OperationCanceledException("Cancelled during SetupOnce", cancellationToken),
        TestNodeState.Cancelled,
        testResultSink,
        results);
      return results;
    }

    if (classOnceState.Exception is not null)
    {
      TestNodeState testNodeState = FailureMark.StateFor(classOnceState.Exception, TestNodeState.Failed);
      await ReportCasesFailedDueToHookAsync(
        type,
        cases,
        classOnceState.Exception,
        testNodeState,
        testResultSink,
        results);
      return results;
    }

    foreach (ReportedTestCase reportedTestCase in cases)
    {
      if (cancellationToken.IsCancellationRequested)
      {
        break;
      }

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
        setupMethodInfo,
        cleanUpMethodInfo,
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
      results.Add(resultTestNodeInfo);
      if (resultTestNodeInfo.State == TestNodeState.Cancelled || cancellationToken.IsCancellationRequested)
      {
        break;
      }
    }

    return results;
  }

  private static async Task<List<TestNodeInfo>> ReportSkippedAsync(
    Type type,
    ReportedTestCase reportedTestCase,
    string? message,
    Func<ReportedTestCase, bool>? casePredicate,
    ITestResultSink testResultSink)
  {
    if (casePredicate is not null && !casePredicate(reportedTestCase))
    {
      return [];
    }

    TestNodeInfo testNodeInfo = TestFilter.SkippedNode(reportedTestCase, message);
    using Activity? activity = JaribuTelemetry.StartTest(
      type,
      reportedTestCase.Method,
      reportedTestCase.Parameters,
      reportedTestCase.InputOrdinal);
    JaribuTelemetry.Complete(activity, TestNodeState.Skipped, exception: null);
    JaribuDurations.Record(
      type,
      reportedTestCase.Method,
      reportedTestCase.InputOrdinal,
      reportedTestCase.Parameters,
      TestNodeState.Skipped,
      duration: null);
    await testResultSink.OnTestStartedAsync(testNodeInfo);
    await testResultSink.OnTestCompletedAsync(testNodeInfo);
    return [testNodeInfo];
  }

  private static async Task<List<TestNodeInfo>> ReportAttributeRejectionAsync(
    Type type,
    MethodInfo methodInfo,
    JaribuAttributeRead.Rejection rejection,
    Func<ReportedTestCase, bool>? casePredicate,
    ITestResultSink testResultSink)
  {
    ReportedTestCase reportedTestCase = TestCaseIdentity.MethodCase(type, methodInfo);
    if (!JaribuAttributeRead.PredicateKeeps(casePredicate, reportedTestCase))
    {
      return [];
    }

    TestNodeInfo testNodeInfo = AttributeRejectionNode(type, methodInfo, rejection);
    using Activity? activity = JaribuTelemetry.StartTest(
      type,
      methodInfo,
      parameters: null,
      inputOrdinal: null);
    JaribuTelemetry.Complete(activity, TestNodeState.Error, rejection.Exception);
    JaribuDurations.Record(
      type,
      methodInfo,
      caseIndex: null,
      parameters: null,
      TestNodeState.Error,
      TimeSpan.Zero);
    await testResultSink.OnTestStartedAsync(testNodeInfo);
    await testResultSink.OnTestCompletedAsync(testNodeInfo);
    return [testNodeInfo];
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
