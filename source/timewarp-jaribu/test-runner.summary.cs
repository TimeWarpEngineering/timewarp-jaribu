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
// The 1.0.0-beta.15 RunAllTests signature (no coverage argument) forwards here.
// EnterRun wraps every class so the exporter flushes once when the run returns,
// including when a class fails.
// A resolved tag filter that executes no test exits 1 after the grand total.
// That includes a run with no registered classes. allowEmpty does not waive it.
// A renamed CI tag cannot turn the leg into a pass.

// Synthetic session so multi-class suites share session fixtures once.
// Cancellation already fails the run. Dispose may finish in the background.
// On a body exception this logs instead of masking it; on the normal
// path it folds into a failing exit code.
// Snapshot so RegisterTests / ClearRegisteredTests during a class cannot tear the list.
// A resolved tag still fails below. allowEmpty does not waive that.
// Print grand total summary when multiple classes were run
#endregion

public static partial class TestRunner
{
  public static async Task<int> RunTests<T>(
    string? filterTag = null,
    bool strictSignatures = false,
    bool allowEmpty = false,
    ITerminal? terminal = null,
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] TautologyOptions? tautology = null,
    IEnumerable<string>? filterTags = null,
    string? excludeTag = null,
    IEnumerable<string>? excludeTags = null,
    CancellationToken cancellationToken = default) where T : class
  {
    bool ownsTerminal = terminal is null;
    ITerminal outputTerminal = terminal ?? new TimeWarpTerminal();
    try
    {
      using TerminalSink terminalSink = new(outputTerminal);
      TestRunStats testRunStats = await RunTestsAsync<T>(
        terminalSink,
        filterTag,
        cancellationToken: cancellationToken,
        strictSignatures: strictSignatures,
        allowEmpty: allowEmpty,
        tautology: tautology,
        filterTags: filterTags,
        excludeTag: excludeTag,
        excludeTags: excludeTags).ConfigureAwait(false);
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

  public static Task<int> RunAllTests(
    string? filterTag,
    bool strictSignatures,
    bool allowEmpty,
    ITerminal? terminal,
    CancellationToken cancellationToken)
  {
    return RunAllTests(
      filterTag,
      strictSignatures,
      allowEmpty,
      terminal,
      coverage: null,
      cancellationToken: cancellationToken);
  }

  public static async Task<int> RunAllTests(
    string? filterTag = null,
    bool strictSignatures = false,
    bool allowEmpty = false,
    ITerminal? terminal = null,
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] RunfileCoverageOptions? coverage = null,
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] TautologyOptions? tautology = null,
    IEnumerable<string>? filterTags = null,
    string? excludeTag = null,
    IEnumerable<string>? excludeTags = null,
    CancellationToken cancellationToken = default)
  {
    int? relaunched = await RunfileCoverage.TryRelaunchAsync(
      coverage,
      terminal,
      cancellationToken).ConfigureAwait(false);
    if (relaunched is int relaunchExitCode)
    {
      return relaunchExitCode;
    }

    JaribuTelemetry.EnterRun();
    bool ownsTerminal = terminal is null;
    ITerminal outputTerminal = terminal ?? new TimeWarpTerminal();
    try
    {
      long clearEpoch = SessionFixture.BeginSession();
      bool disposeFailed = false;
      int exitCode = 1;
      try
      {
        exitCode = await RunAllTestsCore(
          filterTag,
          strictSignatures,
          allowEmpty,
          outputTerminal,
          tautology,
          filterTags,
          excludeTag,
          excludeTags,
          cancellationToken);
      }
      finally
      {
        try
        {
          await SessionFixture.EndHostSessionAsync(clearEpoch, cancellationToken).ConfigureAwait(false);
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
    string? filterTag,
    bool strictSignatures,
    bool allowEmpty,
    ITerminal terminal,
    TautologyOptions? tautologyOptions,
    IEnumerable<string>? filterTags,
    string? excludeTag,
    IEnumerable<string>? excludeTags,
    CancellationToken cancellationToken)
  {
    Type[] registeredClasses = [.. RegisteredTestClasses];
    if (registeredClasses.Length == 0)
    {
#pragma warning disable CA1849 // Terminal.WriteLine is acceptable in this warning context
      terminal.WriteLine(
        "⚠ No test classes registered. Use RegisterTests<T>() to register test classes. " +
        "An empty run fails unless allowEmpty is true.");
#pragma warning restore CA1849
      if (!allowEmpty || cancellationToken.IsCancellationRequested)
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

      TestRunStats testRunStats = await RunRegisteredClassAsync(
        type,
        filterTag,
        strictSignatures,
        allowEmpty,
        terminal,
        tautologyOptions,
        filterTags,
        excludeTag,
        excludeTags,
        cancellationToken).ConfigureAwait(false);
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

    TagSelection tagSelection = TestFilter.Resolve(filterTag, filterTags, excludeTag, excludeTags, TautologyDepthAsyncLocal.Value);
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
    string? filterTag,
    bool strictSignatures,
    bool allowEmpty,
    ITerminal terminal,
    TautologyOptions? tautologyOptions,
    IEnumerable<string>? filterTags,
    string? excludeTag,
    IEnumerable<string>? excludeTags,
    CancellationToken cancellationToken)
  {
    using TerminalSink terminalSink = new(terminal);
    return await RunTestsAsync(
      type,
      terminalSink,
      filterTag,
      cancellationToken: cancellationToken,
      strictSignatures: strictSignatures,
      allowEmpty: allowEmpty,
      tautology: tautologyOptions,
      filterTags: filterTags,
      excludeTag: excludeTag,
      excludeTags: excludeTags).ConfigureAwait(false);
  }
}
