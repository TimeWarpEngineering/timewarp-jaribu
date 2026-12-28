namespace TimeWarp.Jaribu;

#region Purpose
// Sink that discards every event. Tests and benchmarks use it when output is not under test.
#endregion

public sealed class NullSink : ITestResultSink
{
  [global::TimeWarp.SourceGenerators.TypeStemIdentifier("Shipped name")]
  public static readonly NullSink Instance = new();

  private NullSink() { }

  public Task OnTestDiscoveredAsync(TestNodeInfo node)
  {
    ArgumentNullException.ThrowIfNull(node);
    return Task.CompletedTask;
  }

  public Task OnTestStartedAsync(TestNodeInfo node)
  {
    ArgumentNullException.ThrowIfNull(node);
    return Task.CompletedTask;
  }

  public Task OnTestCompletedAsync(TestNodeInfo node)
  {
    ArgumentNullException.ThrowIfNull(node);
    return Task.CompletedTask;
  }

  public Task OnRunStartedAsync(string className, string? filterTag = null)
  {
    ArgumentNullException.ThrowIfNull(className);
    return Task.CompletedTask;
  }

  public Task OnRunCompletedAsync(TestRunStats stats, IReadOnlyList<TestNodeInfo> results)
  {
    ArgumentNullException.ThrowIfNull(stats);
    ArgumentNullException.ThrowIfNull(results);
    return Task.CompletedTask;
  }
}
