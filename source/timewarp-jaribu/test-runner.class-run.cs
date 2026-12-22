namespace TimeWarp.Jaribu;

#region Purpose
// Runs one test class through a sink, including filters, once-hooks, and a run lease.
#endregion

#region Design
// The caller token is ambient for the class run so session-fixture creation
// observes it. After a Cancelled node, later methods and input rows are not
// started. CleanUpOnce still runs when SetupOnce was entered, and it may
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
// with no discoverable tests fails unless allowEmpty is set. A bad hook
// on that empty class is still an Error. A method filter, method predicate,
// or case predicate skips that empty-class node. A case filter that selects
// nothing does not invent a node. A class tag miss emits one Skipped node
// per method and does not run hooks or signature diagnostics. A method
// whose Jaribu attribute constructor throws is an Error node on that path
// too, and the run fails. A class exclude does the same after include, and
// the skip message names that tag. A method tag miss or method exclude is
// Skipped unless that constructor throws.
// Near-miss tests warn unless strictSignatures is set. A method predicate
// or case predicate that selects no nodes omits those strict Error nodes.
// A method-name filter still reports them.
// A class Timeout or TestTag constructor that throws reports each selected
// method as Error and does not open the hook-timeout scope.
// The class span stays open for the whole run, including the tag-miss path
// and session dispose, so method and hook spans parent to it.
// This class run is one durations depth. Only the outermost class depth is recorded.

// Null on the outer run reads the tag environment. Inside a run, null stays off.
// Class tag miss: same nodes discovery lists. No hooks, no signature diagnostics.
// A rejected method stays an Error node, the same as a method tag miss.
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
    string? filterTag = null,
    string? methodNameContains = null,
    Func<MethodInfo, bool>? methodPredicate = null,
    Func<ReportedTestCase, bool>? casePredicate = null,
    bool strictSignatures = false,
    bool allowEmpty = false,
    TautologyOptions? currentTautologyOptions = null,
    IEnumerable<string>? filterTags = null,
    string? excludeTag = null,
    IEnumerable<string>? excludeTags = null,
    CancellationToken cancellationToken = default)
  {
    int filterDepth = TautologyDepthAsyncLocal.Value;
    TautologyOptions tautologyOptions = TautologyOptions.ForRun(currentTautologyOptions, filterDepth);
    using CancellationScope cancellationScope = new(cancellationToken);
    bool classAttributeRejected = JaribuAttributeRead.TryRejectClass(
      type,
      out JaribuAttributeRead.Rejection classRejection);
    HookTimeoutScope? hookTimeoutScope = classAttributeRejected
      ? null
      : new HookTimeoutScope(type);
    bool ownsSession = SessionFixture.TryBeginRunLease(out long runEpoch);

    bool countedDepth = false;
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
        if (!ownsSession)
        {
          return;
        }

        Exception? exception = await TryEndOwnedSessionAsync(runEpoch, cancellationToken)
          .ConfigureAwait(false);
        ownsSession = false;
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

      TagSelection tagSelection = TestFilter.Resolve(
        filterTag,
        filterTags,
        excludeTag,
        excludeTags,
        filterDepth);

      string className = ReportedClassName(type);
      activity = JaribuTelemetry.StartClass(type);

      if (!classAttributeRejected &&
          TestFilter.ClassSkipReason(type, tagSelection) is string classReason)
      {
        await testResultSink.OnRunStartedAsync(className, tagSelection.IncludeLabel);
        foreach (ReportedTestCase reportedTestCase in TestFilter.SelectReportedCases(
          type,
          tagSelection,
          methodNameContains,
          methodPredicate,
          casePredicate))
        {
          if (cancellationToken.IsCancellationRequested)
          {
            break;
          }

          if (JaribuAttributeRead.TryRejectMethod(
            reportedTestCase.Method,
            out JaribuAttributeRead.Rejection methodRejection))
          {
            results.AddRange(
              await ReportAttributeRejectionAsync(
                type,
                reportedTestCase.Method,
                methodRejection,
                casePredicate: null,
                testResultSink));
            continue;
          }

          results.AddRange(await ReportSkippedAsync(
            type,
            reportedTestCase,
            classReason,
            casePredicate: null,
            testResultSink));
        }

        await EndOwnedSessionIntoResultsAsync().ConfigureAwait(false);
        overallStopwatch.Stop();
        int filteredFailures = results.Count(testNodeInfo => TestRunStats.IsFailingState(testNodeInfo.State));
        int filteredSkipped = results.Count(testNodeInfo => testNodeInfo.State == TestNodeState.Skipped);
        TestRunStats filteredStatsTestRunStats = new(
          className,
          startTime,
          overallStopwatch.Elapsed,
          PassedCount: 0,
          FailedCount: filteredFailures,
          SkippedCount: filteredSkipped
        );
        await testResultSink.OnRunCompletedAsync(filteredStatsTestRunStats, results);
        return filteredStatsTestRunStats;
      }

      await testResultSink.OnRunStartedAsync(className, tagSelection.IncludeLabel);

      List<NearMiss> nearMisses = DescribeNearMissTests(type);
      List<MethodInfo> testMethods = DiscoverTests(type).ToList();
      bool classHadTests = testMethods.Count > 0;
      bool selectionFilterActive =
        methodNameContains is not null ||
        methodPredicate is not null ||
        casePredicate is not null;
      bool predicateFilterActive = methodPredicate is not null || casePredicate is not null;

      if (methodNameContains is not null)
      {
        testMethods = [.. testMethods.Where(methodInfo => TestFilter.MethodNameMatches(methodInfo, methodNameContains))];
      }

      if (methodPredicate is not null)
      {
        testMethods = [.. testMethods.Where(methodPredicate)];
      }

      ClassMetadata classMetadata = GetClassMetadata(type);
      HookResolveResult setupResolveHookResolveResult = classMetadata.SetupHookResolveResult;
      HookResolveResult cleanUpResolveHookResolveResult = classMetadata.CleanUpHookResolveResult;
      HookResolveResult setupOnceResolveHookResolveResult = classMetadata.SetupOnceHookResolveResult;
      HookResolveResult cleanUpOnceResolveHookResolveResult = classMetadata.CleanUpOnceHookResolveResult;
      Exception? exception =
        setupResolveHookResolveResult.ValidationErrorException ??
        cleanUpResolveHookResolveResult.ValidationErrorException ??
        setupOnceResolveHookResolveResult.ValidationErrorException ??
        cleanUpOnceResolveHookResolveResult.ValidationErrorException;

      if (classAttributeRejected && !cancellationToken.IsCancellationRequested)
      {
        foreach (MethodInfo methodInfo in testMethods)
        {
          if (cancellationToken.IsCancellationRequested)
          {
            break;
          }

          results.AddRange(
            await ReportAttributeRejectionAsync(
              type,
              methodInfo,
              classRejection,
              casePredicate,
              testResultSink));
        }
      }
      else if (exception is not null && !cancellationToken.IsCancellationRequested)
      {
        bool reported = false;
        foreach (MethodInfo methodInfo in testMethods)
        {
          if (JaribuAttributeRead.TryRejectMethod(
            methodInfo,
            out JaribuAttributeRead.Rejection methodRejection))
          {
            List<TestNodeInfo> rejected = await ReportAttributeRejectionAsync(
              type,
              methodInfo,
              methodRejection,
              casePredicate,
              testResultSink);
            if (rejected.Count > 0)
            {
              reported = true;
              results.AddRange(rejected);
            }

            continue;
          }

          List<ReportedTestCase> cases = SelectCases(
            TestCaseIdentity.EnumerateReportedCases(type, methodInfo, tagSelection),
            casePredicate);
          if (cases.Count == 0)
          {
            continue;
          }

          reported = true;
          await ReportCasesFailedDueToHookAsync(
            type,
            cases,
            exception,
            TestNodeState.Error,
            testResultSink,
            results);
        }

        if (!reported && !classHadTests && !selectionFilterActive)
        {
          await EmitSyntheticHookFailureAsync(
            type,
            "HookSignature",
            exception,
            testResultSink,
            results,
            testNodeState: TestNodeState.Error,
            lookupMethod: false).ConfigureAwait(false);
        }
      }
      else if (!classAttributeRejected)
      {
        ClassOnceState classOnceState = new()
        {
          SetupOnceMethodInfo = setupOnceResolveHookResolveResult.MethodInfo,
          CleanUpOnceMethodInfo = cleanUpOnceResolveHookResolveResult.MethodInfo
        };

        try
        {
          foreach (MethodInfo methodInfo in testMethods)
          {
            if (cancellationToken.IsCancellationRequested)
            {
              break;
            }

            List<TestNodeInfo> methodResults = await RunTestWithSinkAsync(
              type,
              methodInfo,
              testResultSink,
              tagSelection,
              classOnceState,
              casePredicate,
              setupResolveHookResolveResult.MethodInfo,
              cleanUpResolveHookResolveResult.MethodInfo,
              tautologyOptions,
              cancellationToken);
            results.AddRange(methodResults);
            if (cancellationToken.IsCancellationRequested ||
                methodResults.Exists(testNodeInfo => testNodeInfo.State == TestNodeState.Cancelled))
            {
              break;
            }
          }
        }
        finally
        {
          if (classOnceState.SetupOnceInvoked && classOnceState.CleanUpOnceMethodInfo is not null)
          {
            try
            {
              WaitKind waitKind = await InvokeOnceHookAsync(classOnceState.CleanUpOnceMethodInfo, cancellationToken)
                .ConfigureAwait(false);
              if (waitKind == WaitKind.TimedOut)
              {
                int milliseconds = CurrentHookTimeoutMilliseconds ?? 0;
                TimeoutException timeoutException = new(TimeoutAfter(milliseconds, "CleanUpOnce"));
                await EmitSyntheticHookFailureAsync(
                  type,
                  "CleanUpOnce",
                  timeoutException,
                  testResultSink,
                  results,
                  timeoutException.Message,
                  TestNodeState.Timeout).ConfigureAwait(false);
              }
            }
            catch (Exception cleanUpException) when (!cancellationToken.IsCancellationRequested)
            {
              await EmitSyntheticHookFailureAsync(type, "CleanUpOnce", cleanUpException, testResultSink, results);
            }
            catch (Exception cleanUpException) when (cancellationToken.IsCancellationRequested)
            {
              Trace.TraceError("CleanUpOnce failed during cancellation: {0}", cleanUpException);
            }
          }
        }
      }

      await ApplySignatureDiagnosticsAsync(
        type,
        nearMisses,
        classHadTests,
        strictSignatures,
        allowEmpty,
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

      if (ownsSession)
      {
        await EndOwnedSessionWithoutMaskingAsync(runEpoch, testResultSink, cancellationToken).ConfigureAwait(false);
      }

      if (enteredClass)
      {
        JaribuDurations.ExitClass();
      }

      hookTimeoutScope?.Dispose();
      JaribuTelemetry.CompleteClass(activity, results);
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
