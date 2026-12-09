namespace TimeWarp.Jaribu;

#region Purpose
// Sink that receives discovery, start, completion, and class-run events.
#endregion

public interface ITestResultSink
{
  Task OnTestDiscoveredAsync([global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] TestNodeInfo node);

  Task OnTestStartedAsync([global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] TestNodeInfo node);

  Task OnTestCompletedAsync([global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] TestNodeInfo node);

  Task OnRunStartedAsync(string className, string? filterTag = null);

  Task OnRunCompletedAsync([global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] TestRunStats stats, IReadOnlyList<TestNodeInfo> results);
}
