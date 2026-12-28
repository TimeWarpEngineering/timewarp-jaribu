namespace TimeWarp.Jaribu;

#region Purpose
// One discovered or executed test node: identity, state, timing, and failure text.
#endregion

public record TestNodeInfo
(
  string Uid,
  string DisplayName,
  [global::TimeWarp.SourceGenerators.TypeStemIdentifier("Shipped name")] TestNodeState State,
  TimeSpan? Duration = null,
  Exception? Exception = null,
  string? Message = null,
  IReadOnlyList<object?>? Parameters = null,
  [global::TimeWarp.SourceGenerators.TypeStemIdentifier("Shipped name")] MethodInfo? Method = null,
  DateTimeOffset? StartTime = null,
  DateTimeOffset? EndTime = null
);
