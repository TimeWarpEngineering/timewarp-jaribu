namespace TimeWarp.Jaribu;

#region Purpose
// Terminal-sink entry points and the multi-class grand-total summary.
#endregion

#region Design
// RunAllTests owns one terminal for the call unless the caller passes one.
// Class sinks, the empty-registration line, session-dispose failures, and the
// grand total all write there. A caller-owned terminal is not disposed.
// A coverage request relaunches before that terminal and before the session.
// The parent returns the child's exit code and does not run tests.
// EnterRun wraps every class so the exporter flushes once when the run returns,
// including when a class fails.
// RunAllTests resolves tags once for all classes and the grand total.
// A resolved tag filter that executes no test exits 1 after the grand total.
// That includes a run with no registered classes. TestRunOptions.AllowEmpty does not waive it.
// RunAllTests also fails when class or method filters produce no nodes across
// all classes, even with AllowEmpty. [Skip] nodes count as name matches.
// If tags removed every name match, report the tags that emptied the run.
// A renamed CI tag cannot turn the leg into a pass.

// Synthetic session so multi-class suites share session fixtures once.
// Cancellation already fails the run. Dispose may finish in the background.
// On a body exception this logs instead of masking it; on the normal
// path it folds into a failing exit code.
// Snapshot so RegisterTests / ClearRegisteredTests during a class cannot tear the list.
// Print grand total summary when multiple classes were run
#endregion

public static partial class TestRunner
{
  public static async Task<int> RunTests<T>(
    TestRunOptions? testRunOptions = null,
    CancellationToken cancellationToken = default) where T : class
  {
    testRunOptions ??= new();
    bool ownsTerminal = testRunOptions.Terminal is null;
    ITerminal outputTerminal = testRunOptions.Terminal ?? new TimeWarpTerminal();
    try
    {
      using TerminalSink terminalSink = new(outputTerminal);
      TestRunStats testRunStats = await RunTestsAsyncCore(
        typeof(T), terminalSink, testRunOptions, TestFilter.Resolve(testRunOptions, ActiveRunDepth), cancellationToken).ConfigureAwait(false);
      await WriteFilteredCountAsync(outputTerminal, testRunStats.FilteredCount).ConfigureAwait(false);
      TautologyReport.Write(outputTerminal, testRunStats.TautologyFindings);
      return ExitCodeFor(testRunStats, cancellationToken);
    }
    finally
    {
      if (ownsTerminal && outputTerminal is IDisposable disposable)
      {
        disposable.Dispose();
      }
    }
  }

  private static async Task WriteFilteredCountAsync(ITerminal terminal, int count)
  {
    if (count > 0)
    {
      await terminal.WriteLineAsync($"Filtered out by tag: {count}").ConfigureAwait(false);
    }
  }

  public static async Task<int> RunAllTests(
    TestRunOptions? testRunOptions = null,
    CancellationToken cancellationToken = default)
  {
    testRunOptions ??= new();
    int? relaunched = await RunfileCoverage.TryRelaunchAsync(
      testRunOptions.RunfileCoverageOptions,
      testRunOptions.Terminal,
      cancellationToken).ConfigureAwait(false);
    if (relaunched is int relaunchExitCode)
    {
      return relaunchExitCode;
    }

    TagSelection tagSelection = TestFilter.Resolve(testRunOptions, ActiveRunDepth);
    JaribuTelemetry.EnterRun();
    bool ownsTerminal = testRunOptions.Terminal is null;
    ITerminal outputTerminal = testRunOptions.Terminal ?? new TimeWarpTerminal();
    try
    {
      TestSession testSession = BeginTestSession();
      bool disposeFailed = false;
      int exitCode = 1;
      try
      {
        exitCode = await RunAllTestsCore(
          testRunOptions, tagSelection, outputTerminal, cancellationToken).ConfigureAwait(false);
      }
      finally
      {
        try
        {
          await EndTestSessionAsync(testSession, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
#pragma warning disable CA1031 // Host boundary: dispose failure must fail the run, not crash it
        catch (Exception exception)
#pragma warning restore CA1031
        {
          disposeFailed = true;
#pragma warning disable CA1849
          outputTerminal.WriteLine($"✗ Session fixture dispose failed: {exception.Message}");
#pragma warning restore CA1849
        }
      }

      if (disposeFailed || cancellationToken.IsCancellationRequested)
      {
        return 1;
      }

      return exitCode;
    }
    finally
    {
      JaribuTelemetry.ExitRun();
      if (ownsTerminal && outputTerminal is IDisposable disposable)
      {
        disposable.Dispose();
      }
    }
  }

  private static async Task<int> RunAllTestsCore(
    TestRunOptions testRunOptions,
    TagSelection tagSelection,
    ITerminal terminal,
    CancellationToken cancellationToken)
  {
    Type[] registeredClasses = [.. RegisteredTestClasses];
    if (registeredClasses.Length == 0)
    {
#pragma warning disable CA1849 // Terminal.WriteLine is acceptable in this warning context
      terminal.WriteLine(
        "⚠ No test classes registered. Use RegisterTests<T>() to register test classes. " +
        $"An empty run fails unless {nameof(TestRunOptions)}.{nameof(TestRunOptions.AllowEmpty)} is true.");
#pragma warning restore CA1849
      if (!testRunOptions.AllowEmpty || cancellationToken.IsCancellationRequested)
      {
        return 1;
      }
    }

    List<TestRunStats> allStats = [];
    List<TautologyFinding> findings = [];

    foreach (Type type in registeredClasses)
    {
      if (cancellationToken.IsCancellationRequested)
      {
        break;
      }

      if (!testRunOptions.MatchesClass(type))
      {
        continue;
      }

      TestRunStats testRunStats = await RunRegisteredClassAsync(
        type, testRunOptions, tagSelection, terminal, cancellationToken).ConfigureAwait(false);
      allStats.Add(testRunStats);
      findings.AddRange(testRunStats.TautologyFindings);
    }

    int totalPassed = allStats.Sum(testRunStats => testRunStats.PassedCount);
    int totalFailed = allStats.Sum(testRunStats => testRunStats.FailedCount);
    int totalSkipped = allStats.Sum(testRunStats => testRunStats.SkippedCount);

    if (allStats.Count > 1)
    {
      int totalTests = totalPassed + totalFailed + totalSkipped;

#pragma warning disable CA1849
      terminal
        .WriteRule(ruleBuilder => ruleBuilder.Title("Grand Total").Style(LineStyle.Doubled))
        .WriteTable(tableBuilder =>
        {
          tableBuilder
            .AddColumn("Class")
            .AddColumn("Passed", Alignment.Right)
            .AddColumn("Failed", Alignment.Right)
            .AddColumn("Skipped", Alignment.Right)
            .AddColumn("Total", Alignment.Right)
            .Border(BorderStyle.Rounded);

          foreach (TestRunStats testRunStats in allStats)
          {
            tableBuilder.AddRow
            (
              testRunStats.ClassName,
              testRunStats.PassedCount.ToString(CultureInfo.InvariantCulture).Green(),
              testRunStats.FailedCount > 0
                ? testRunStats.FailedCount.ToString(CultureInfo.InvariantCulture).Red()
                : testRunStats.FailedCount.ToString(CultureInfo.InvariantCulture),
              testRunStats.SkippedCount > 0
                ? testRunStats.SkippedCount.ToString(CultureInfo.InvariantCulture).Yellow()
                : testRunStats.SkippedCount.ToString(CultureInfo.InvariantCulture),
              testRunStats.TotalTests.ToString(CultureInfo.InvariantCulture)
            );
          }
        })
        .WriteLine(string.Empty)
        .WriteLine($"{"Total:".Bold()} {totalTests.ToString(CultureInfo.InvariantCulture)}")
        .WriteLine($"{"Passed:".Green()} {totalPassed.ToString(CultureInfo.InvariantCulture)}");

      if (totalFailed > 0)
      {
        terminal.WriteLine($"{"Failed:".Red()} {totalFailed.ToString(CultureInfo.InvariantCulture)}");
      }

      if (totalSkipped > 0)
      {
        terminal.WriteLine($"{"Skipped:".Yellow()} {totalSkipped.ToString(CultureInfo.InvariantCulture)}");
      }
#pragma warning restore CA1849
    }

    int filteredCount = allStats.Sum(testRunStats => testRunStats.FilteredCount);
    await WriteFilteredCountAsync(terminal, filteredCount).ConfigureAwait(false);

    bool noNodes = totalPassed + totalFailed + totalSkipped == 0;
    if (noNodes && filteredCount > 0 && !cancellationToken.IsCancellationRequested)
    {
      string includeOption = tagSelection.IncludeLabel is string label ? $" --filter-tag '{label}'" : string.Empty;
      string excludeOption = tagSelection.Exclude.Count == 0
        ? string.Empty
        : $" --exclude-tag '{string.Join(", ", tagSelection.Exclude)}'";
      await terminal.WriteLineAsync($"Tag filters removed every matching test:{includeOption}{excludeOption}.")
        .ConfigureAwait(false);
      return 1;
    }

    string? classFilter = testRunOptions.ClassNameContains;
    string? methodFilter = testRunOptions.MethodNameContains;
    if ((classFilter is not null || methodFilter is not null) &&
        noNodes &&
        !cancellationToken.IsCancellationRequested)
    {
      string classOption = classFilter is null ? string.Empty : $" --filter-class '{classFilter}'";
      string methodOption = methodFilter is null ? string.Empty : $" --filter-method '{methodFilter}'";
      await terminal.WriteLineAsync($"No tests matched{classOption}{methodOption}.").ConfigureAwait(false);
      return 1;
    }

    string? resolvedTag = tagSelection.IncludeLabel;
    if (resolvedTag is not null &&
        totalPassed + totalFailed == 0 &&
        !cancellationToken.IsCancellationRequested)
    {
      await terminal.WriteLineAsync(
        $"No tests executed for tag '{resolvedTag}'. A tag filter that selects nothing fails the run.")
        .ConfigureAwait(false);
      return 1;
    }

    TautologyReport.Write(terminal, findings);
    return allStats.Any(testRunStats => !testRunStats.Success) ? 1 : 0;
  }

  private static async Task<TestRunStats> RunRegisteredClassAsync(
    Type type,
    TestRunOptions testRunOptions,
    TagSelection tagSelection,
    ITerminal terminal,
    CancellationToken cancellationToken)
  {
    using TerminalSink terminalSink = new(terminal);
    return await RunTestsAsyncCore(
      type, terminalSink, testRunOptions, tagSelection, cancellationToken).ConfigureAwait(false);
  }
}
