namespace TimeWarp.Jaribu;

#region Purpose
// Settings shared by test discovery, sink runs, and terminal runs.
#endregion

#region Design
// Each list entry is one literal tag. Null allows the corresponding environment
// variable at depth zero. An empty list explicitly disables that filter.
// Terminal applies to terminal runs only. RunfileCoverageOptions applies only to RunAllTests.
#endregion

public sealed record TestRunOptions
{
  public IEnumerable<string>? IncludeTags { get; init; }
  public IEnumerable<string>? ExcludeTags { get; init; }
  public string? MethodNameContains { get; init; }
  public Func<MethodInfo, bool>? MethodPredicate { get; init; }
  public Func<ReportedTestCase, bool>? CasePredicate { get; init; }
  public bool StrictSignatures { get; init; }
  public bool AllowEmpty { get; init; }
  public TautologyOptions? TautologyOptions { get; init; }
  public ITerminal? Terminal { get; init; }
  public RunfileCoverageOptions? RunfileCoverageOptions { get; init; }
}
