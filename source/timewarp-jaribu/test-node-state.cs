namespace TimeWarp.Jaribu;

#region Purpose
// Lifecycle states a test node can report, aligned with the testing platform.
#endregion

public enum TestNodeState
{
  Discovered,
  InProgress,
  Passed,
  Failed,
  Skipped,
  Timeout,
  Error,
  Cancelled
}
