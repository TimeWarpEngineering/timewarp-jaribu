namespace TimeWarp.Jaribu;

#region Purpose
// Counts and timing for one class run.
#endregion

public record TestRunStats
(
  string ClassName,
  DateTimeOffset StartTime,
  TimeSpan Duration,
  int PassedCount,
  int FailedCount,
  int SkippedCount
)
{
  public int FilteredCount { get; init; }

  public int TotalTests => PassedCount + FailedCount + SkippedCount;

  public bool Success => FailedCount == 0;

  public IReadOnlyList<string> SignatureWarnings { get; init; } = [];

  public IReadOnlyList<TautologyFinding> TautologyFindings { get; init; } = [];

  public static bool IsFailingState([global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] TestNodeState state)
  {
    return state is TestNodeState.Failed
      or TestNodeState.Error
      or TestNodeState.Timeout
      or TestNodeState.Cancelled;
  }
}
