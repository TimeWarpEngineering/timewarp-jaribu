namespace TimeWarp.Jaribu;

#region Purpose
// One test's tautology score and the one-line reason the report prints.
#endregion

public sealed record TautologyFinding(
  string TestId,
  string Rule,
  string Reason,
  string Location,
  int Covered,
  int Proven,
  double Seconds,
  double KillsPerSecond,
  bool Violation,
  bool Known);
