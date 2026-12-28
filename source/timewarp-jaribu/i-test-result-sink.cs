namespace TimeWarp.Jaribu;

#region Purpose
// Sink that receives discovery, start, completion, and class-run events.
#endregion

public interface ITestResultSink
{
  Task OnTestDiscoveredAsync([global::TimeWarp.SourceGenerators.TypeStemIdentifier("Shipped name")] TestNodeInfo node);

  Task OnTestStartedAsync([global::TimeWarp.SourceGenerators.TypeStemIdentifier("Shipped name")] TestNodeInfo node);

  Task OnTestCompletedAsync([global::TimeWarp.SourceGenerators.TypeStemIdentifier("Shipped name")] TestNodeInfo node);

  Task OnRunStartedAsync(string className, string? filterTag = null);

  Task OnRunCompletedAsync([global::TimeWarp.SourceGenerators.TypeStemIdentifier("Shipped name")] TestRunStats stats, IReadOnlyList<TestNodeInfo> results);
}
