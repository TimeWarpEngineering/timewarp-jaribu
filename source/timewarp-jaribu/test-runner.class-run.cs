namespace TimeWarp.Jaribu;

#region Purpose
// Runs one test class through a sink, including filters, once-hooks, and a session reference.
#endregion

#region Design
// The caller token is ambient for the class run so session-fixture creation
// observes it. After a Cancelled node, later methods and input rows are not
// started. SetupOnce cancellation still reports all selected rows of the
// affected method as Cancelled. CleanUpOnce still runs when SetupOnce was entered, and it may
// overlap a SetupOnce that the wait already abandoned. A CleanUpOnce that
// throws before it returns a task, after the token has fired, is traced.
// It does not leave the class run, so the owned session still ends and the
// sink still completes. The same failure with no cancellation stays a
// synthetic node. A class TimeoutAttribute or DefaultHookTimeout also bounds
// SetupOnce, CleanUpOnce, and session fixture creation for this run.
// A SetupOnce body failure is Failed. Fixture creation from that hook is
// Error, and a fixture or hook timeout is Timeout. A CleanUpOnce timeout
// is a synthetic Timeout node. Setup and CleanUp use the same signature
// check as the once-hooks and are cached per class. A class
// with no discoverable tests fails unless TestRunOptions.AllowEmpty is set. A bad hook
// on that empty class is still an Error. A method filter, method predicate,
// or case predicate skips that empty-class node. A case filter that selects
// nothing does not invent a node. Tag filters remove methods before hook
// validation and row expansion. Attribute rejections remain visible as Errors.
// Near-miss tests warn unless TestRunOptions.StrictSignatures is set. A method predicate
// or case predicate that selects no nodes omits those strict Error nodes.
// A method-name filter still reports them.
// A class Timeout or TestTag constructor that throws reports each selected
// method as Error and does not open the hook-timeout scope.
// The class span stays open for the whole run, including the tag-miss path
// and session dispose, so method and hook spans parent to it.
// This class run is one durations depth. Only the outermost class depth is recorded.

// Notify sink that run is starting
// Selection filters: omit methods (no Skipped nodes) before execution.
// Bad hook signature: fail the nodes discovery lists, without invoking hooks.
// A filter that selects nothing stays empty. An empty class still
// reports the bad hook, because there is no test node to carry it.
// The node does not look up a user method named HookSignature.
// Calculate stats
// Notify sink that run is completed
#endregion

public static partial class TestRunner
{
  private static readonly AsyncLocal<int> TautologyDepthAsyncLocal = new();

  internal static int ActiveRunDepth => TautologyDepthAsyncLocal.Value;

  private static async Task<TestRunStats> RunTestsAsyncCore(
    Type type,
    ITestResultSink testResultSink,
    TestRunOptions testRunOptions,
    TagSelection tagSelection,
    CancellationToken cancellationToken)
  {
    if (!testRunOptions.MatchesClass(type))
    {
      return new TestRunStats(type.Name, DateTimeOffset.Now, TimeSpan.Zero, 0, 0, 0);
    }

    TautologyOptions tautologyOptions = TautologyOptions.ForRun(testRunOptions.TautologyOptions, ActiveRunDepth);
    using CancellationScope cancellationScope = new(cancellationToken);
    ClassMetadata classMetadata = GetClassMetadata(type);
    bool classAttributeRejected = classMetadata.TryReject(out JaribuAttributeRead.Rejection classRejection);
    HookTimeoutScope? hookTimeoutScope = classAttributeRejected
      ? null
      : new HookTimeoutScope(type);
    TestSession testSession = TestSession.BeginRun();
    bool sessionReleased = false;

    bool countedDepth = false;
    int filteredCount = 0;
    Activity? activity = null;
    List<TestNodeInfo> results = [];
    JaribuTelemetry.EnterRun();
    bool enteredClass = false;
    try
    {
      JaribuDurations.EnterClass();
      enteredClass = true;
      TautologyDepthAsyncLocal.Value++;
      countedDepth = true;
      DateTimeOffset startTime = DateTimeOffset.Now;
      Stopwatch overallStopwatch = Stopwatch.StartNew();

      async Task EndOwnedSessionIntoResultsAsync()
      {
        if (sessionReleased)
        {
          return;
        }

        Exception? exception = await TryEndOwnedSessionAsync(testSession, cancellationToken)
          .ConfigureAwait(false);
        sessionReleased = true;
        if (exception is not null)
        {
          await EmitSyntheticHookFailureAsync
          (
            type,
            "SessionFixtureDispose",
            exception,
            testResultSink,
            results,
            $"Session fixture dispose failed: {exception.Message}"
          ).ConfigureAwait(false);
        }
      }

      string className = ReportedClassName(type);
      activity = JaribuTelemetry.StartClass(type);

      await testResultSink.OnRunStartedAsync(className, tagSelection.IncludeLabel);

      ClassPlan classPlan = PlanClass(
        type, testRunOptions, tagSelection, classMetadata, classAttributeRejected ? classRejection : null);
      filteredCount = classPlan.FilteredCount;
      List<NearMiss> nearMisses = classPlan.ClassMatches ? DescribeNearMissTests(type) : [];
      bool selectionFilterActive = !classPlan.ClassMatches ||
        testRunOptions.MethodNameContains is not null ||
        testRunOptions.MethodPredicate is not null ||
        testRunOptions.CasePredicate is not null;
      bool predicateFilterActive = testRunOptions.MethodPredicate is not null || testRunOptions.CasePredicate is not null;

      if (!classAttributeRejected && !classPlan.HadTests && !selectionFilterActive &&
          !cancellationToken.IsCancellationRequested && classPlan.HookException is Exception hookException)
      {
        await EmitSyntheticHookFailureAsync(
          type,
          "HookSignature",
          hookException,
          testResultSink,
          results,
          testNodeState: TestNodeState.Error).ConfigureAwait(false);
      }

      ClassOnceState classOnceState = new()
      {
        SetupOnceMethodInfo = classMetadata.SetupOnceHookResolveResult.MethodInfo,
        CleanUpOnceMethodInfo = classMetadata.CleanUpOnceHookResolveResult.MethodInfo
      };

      try
      {
        MethodInfo? cancelledSetupMethodInfo = null;
        foreach (PlannedCase plannedCase in classPlan.Cases)
        {
          if (cancelledSetupMethodInfo is not null
            ? plannedCase.ReportedTestCase.Method != cancelledSetupMethodInfo
            : cancellationToken.IsCancellationRequested)
          {
            break;
          }

          ReportedTestCase reportedTestCase = plannedCase.ReportedTestCase;
          TestNodeInfo testNodeInfo = plannedCase switch
          {
            RejectCase rejectCase => await ReportCaseAsync(
              type, reportedTestCase, rejectCase.TestNodeInfo, testResultSink),
            SkipCase skipCase => await ReportCaseAsync(
              type, reportedTestCase, TestFilter.SkippedNode(reportedTestCase, skipCase.Reason), testResultSink),
            ExecuteCase => await ExecuteCaseAsync(
              type, reportedTestCase, testResultSink, classOnceState, classMetadata, tautologyOptions, cancellationToken)
          };
          results.Add(testNodeInfo);
          if (testNodeInfo.State == TestNodeState.Cancelled)
          {
            if (classOnceState.SetupInvocationOutcome.InvocationKind != InvocationKind.Cancelled)
            {
              break;
            }

            cancelledSetupMethodInfo = reportedTestCase.Method;
          }
        }
      }
      finally
      {
        if (classOnceState.SetupOnceInvoked && classOnceState.CleanUpOnceMethodInfo is not null)
        {
          InvocationOutcome invocationOutcome = await InvokeHookAsync(
            classOnceState.CleanUpOnceMethodInfo, cancellationToken).ConfigureAwait(false);
          if (invocationOutcome.InvocationKind == InvocationKind.Cancelled)
          {
            if (invocationOutcome.Exception is Exception cancelledException && cancelledException is not OperationCanceledException)
            {
              Trace.TraceError("CleanUpOnce failed during cancellation: {0}", cancelledException);
            }
          }
          else if (invocationOutcome.Exception is Exception cleanupException)
          {
            await EmitSyntheticHookFailureAsync(
              type,
              "CleanUpOnce",
              cleanupException,
              testResultSink,
              results,
              invocationOutcome.InvocationKind == InvocationKind.TimedOut ? cleanupException.Message : null,
              invocationOutcome.TestNodeState,
              classOnceState.CleanUpOnceMethodInfo).ConfigureAwait(false);
          }
        }
      }

      await ApplySignatureDiagnosticsAsync(
        type,
        nearMisses,
        classPlan.HadTests,
        testRunOptions.StrictSignatures,
        testRunOptions.AllowEmpty,
        selectionFilterActive,
        predicateFilterActive,
        cancellationToken.IsCancellationRequested,
        testResultSink,
        results).ConfigureAwait(false);

      await EndOwnedSessionIntoResultsAsync().ConfigureAwait(false);

      overallStopwatch.Stop();

      int passedCount = results.Count(testNodeInfo => testNodeInfo.State == TestNodeState.Passed);
      int failedCount = results.Count(testNodeInfo => TestRunStats.IsFailingState(testNodeInfo.State));
      int skippedCount = results.Count(testNodeInfo => testNodeInfo.State == TestNodeState.Skipped);

      TestRunStats testRunStats = new(
        className,
        startTime,
        overallStopwatch.Elapsed,
        passedCount,
        failedCount,
        skippedCount
      )
      {
        FilteredCount = filteredCount,
        SignatureWarnings = [.. nearMisses.Select(nearMiss => nearMiss.Message)],
        TautologyFindings = Findings(results)
      };

      await testResultSink.OnRunCompletedAsync(testRunStats, results);

      return testRunStats;
    }
    finally
    {
      if (countedDepth)
      {
        TautologyDepthAsyncLocal.Value--;
      }

      if (!sessionReleased)
      {
        await EndOwnedSessionWithoutMaskingAsync(testSession, testResultSink, cancellationToken).ConfigureAwait(false);
      }

      if (enteredClass)
      {
        JaribuDurations.ExitClass();
      }

      hookTimeoutScope?.Dispose();
      JaribuTelemetry.CompleteClass(activity, results, filteredCount);
      activity?.Dispose();
      JaribuTelemetry.ExitRun();
    }
  }

  private static TautologyFinding[] Findings(List<TestNodeInfo> results)
  {
    List<TautologyFinding> findings = [];
    foreach (TestNodeInfo testNodeInfo in results)
    {
      if (testNodeInfo.Tautology is TautologyFinding tautologyFinding)
      {
        findings.Add(tautologyFinding);
      }
    }

    return [.. findings];
  }
}
