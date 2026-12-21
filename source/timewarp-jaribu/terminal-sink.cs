namespace TimeWarp.Jaribu;

#region Purpose
// Console sink that prints colored test results through TimeWarp.Terminal.
#endregion

public sealed class TerminalSink : ITestResultSink, IDisposable
{
  private const int MinimumMessageWidth = 3;

  private readonly ITerminal Terminal;
  private readonly int MaxMessageWidth;
  private readonly bool OwnsTerminal;
  private bool IsDisposed;

  public TerminalSink(ITerminal terminal, int maxMessageWidth = 50)
    : this(terminal, ownsTerminal: false, maxMessageWidth)
  {
  }

  public TerminalSink()
    : this(new TimeWarpTerminal(), ownsTerminal: true, maxMessageWidth: 50)
  {
  }

  private TerminalSink(ITerminal terminal, bool ownsTerminal, int maxMessageWidth)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    Terminal = terminal;
    OwnsTerminal = ownsTerminal;
    MaxMessageWidth = Math.Max(maxMessageWidth, MinimumMessageWidth);
  }

  internal void WriteDiagnostic(string message)
  {
    ArgumentNullException.ThrowIfNull(message);
#pragma warning disable CA1849
    Terminal.WriteLine(message);
#pragma warning restore CA1849
  }

  public void Dispose()
  {
    if (IsDisposed)
    {
      return;
    }

    if (OwnsTerminal && Terminal is IDisposable disposable)
    {
      disposable.Dispose();
    }

    IsDisposed = true;
  }

  public Task OnTestDiscoveredAsync(TestNodeInfo node)
  {
    ArgumentNullException.ThrowIfNull(node);
    return Task.CompletedTask;
  }

  public Task OnTestStartedAsync(TestNodeInfo node)
  {
    ArgumentNullException.ThrowIfNull(node);
#pragma warning disable CA1849
    Terminal.WriteLine($"Test: {TestHelpers.FormatTestName(node.DisplayName)}");
#pragma warning restore CA1849
    return Task.CompletedTask;
  }

  public Task OnTestCompletedAsync(TestNodeInfo node)
  {
    ArgumentNullException.ThrowIfNull(node);
    string line = node.State switch
    {
      TestNodeState.Discovered => "  · DISCOVERED",
      TestNodeState.InProgress => "  … IN PROGRESS",
      TestNodeState.Passed => "  ✓ PASSED",
      TestNodeState.Failed => $"  ✗ FAILED: {node.Message ?? node.Exception?.Message ?? "Unknown"}",
      TestNodeState.Skipped => $"  ⚠ SKIPPED: {node.Message ?? "No reason"}",
      TestNodeState.Timeout => $"  ✗ TIMEOUT: {node.Message ?? node.Exception?.Message ?? "Exceeded limit"}",
      TestNodeState.Error => $"  ✗ ERROR: {node.Message ?? node.Exception?.Message ?? "Unknown"}",
      TestNodeState.Cancelled => "  ⚠ CANCELLED",
      _ => $"  ? {node.State}"
    };
#pragma warning disable CA1849
    Terminal.WriteLine(line);
    Terminal.WriteLine(string.Empty);
#pragma warning restore CA1849
    return Task.CompletedTask;
  }

  public Task OnRunStartedAsync(string className, string? filterTag = null)
  {
    ArgumentNullException.ThrowIfNull(className);
#pragma warning disable CA1849
    Terminal.WriteLine($"🧪 Testing {className}...");
    if (filterTag is not null)
    {
      Terminal.WriteLine($"   (filtered by tag: {filterTag})");
    }

    Terminal.WriteLine(string.Empty);
#pragma warning restore CA1849
    return Task.CompletedTask;
  }

  public Task OnRunCompletedAsync(TestRunStats stats, IReadOnlyList<TestNodeInfo> results)
  {
    ArgumentNullException.ThrowIfNull(stats);
    ArgumentNullException.ThrowIfNull(results);
#pragma warning disable CA1849
    Terminal.WriteTable(tableBuilder =>
    {
      tableBuilder
        .AddColumn("Test")
        .AddColumn("Status")
        .AddColumn("Duration", Alignment.Right)
        .AddColumn("Message")
        .Border(BorderStyle.Rounded);

      foreach (TestNodeInfo testNodeInfo in results)
      {
        string status = testNodeInfo.State switch
        {
          TestNodeState.Discovered => "· Disc",
          TestNodeState.InProgress => "… Run",
          TestNodeState.Passed => "✓ Pass".Green(),
          TestNodeState.Failed => "X Fail".Red(),
          TestNodeState.Skipped => "⚠ Skip".Yellow(),
          TestNodeState.Timeout => "⏱ Timeout".Red(),
          TestNodeState.Error => "✗ Error".Red(),
          TestNodeState.Cancelled => "⚠ Cancel".Yellow(),
          _ => testNodeInfo.State.ToString()
        };

        string duration = testNodeInfo.Duration.HasValue
          ? $"{testNodeInfo.Duration.Value.TotalSeconds:F2}s"
          : "-";

        string message = testNodeInfo.State switch
        {
          TestNodeState.Discovered => "Discovered",
          TestNodeState.InProgress => "In progress",
          TestNodeState.Passed => "Completed successfully",
          TestNodeState.Skipped => testNodeInfo.Message ?? "Skipped",
          TestNodeState.Failed => testNodeInfo.Message ?? testNodeInfo.Exception?.Message ?? "Failed",
          TestNodeState.Timeout => testNodeInfo.Message ?? "Timeout",
          TestNodeState.Error => testNodeInfo.Message ?? testNodeInfo.Exception?.Message ?? "Error",
          TestNodeState.Cancelled => "Cancelled",
          _ => string.Empty
        };

        if (message.Length > MaxMessageWidth)
        {
          message = string.Concat(message.AsSpan(0, MaxMessageWidth - 3), "...");
        }

        tableBuilder.AddRow(TestHelpers.FormatTestName(testNodeInfo.DisplayName), status, duration, message);
      }
    });

    Terminal.WriteLine(string.Empty);
    Terminal.WriteLine($"{"Total:".Bold()} {stats.TotalTests.ToString(CultureInfo.InvariantCulture)}");
    Terminal.WriteLine($"{"Passed:".Green()} {stats.PassedCount.ToString(CultureInfo.InvariantCulture)}");
    if (stats.FailedCount > 0)
    {
      Terminal.WriteLine($"{"Failed:".Red()} {stats.FailedCount.ToString(CultureInfo.InvariantCulture)}");
    }

    if (stats.SkippedCount > 0)
    {
      Terminal.WriteLine($"{"Skipped:".Yellow()} {stats.SkippedCount.ToString(CultureInfo.InvariantCulture)}");
    }

    foreach (string warning in stats.SignatureWarnings)
    {
      Terminal.WriteLine($"{"⚠".Yellow()} {warning}");
    }
#pragma warning restore CA1849

    return Task.CompletedTask;
  }
}
