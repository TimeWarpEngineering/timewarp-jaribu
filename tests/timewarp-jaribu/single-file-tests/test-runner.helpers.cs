#region Purpose
// Collect completed nodes and class statistics, and isolate registry changes in runner tests.
#endregion

namespace TestRunner_;

sealed class RunnerCollectingSink : ITestResultSink
{
  public List<TestRunStats> ClassStats { get; } = [];
  public List<TestNodeInfo> Results { get; } = [];

  public Task OnTestDiscoveredAsync(TestNodeInfo node) => Task.CompletedTask;
  public Task OnTestStartedAsync(TestNodeInfo node) => Task.CompletedTask;

  public Task OnTestCompletedAsync(TestNodeInfo node)
  {
    Results.Add(node);
    return Task.CompletedTask;
  }

  public Task OnRunStartedAsync(string className, string? filterTag = null) => Task.CompletedTask;

  public Task OnRunCompletedAsync(TestRunStats stats, IReadOnlyList<TestNodeInfo> results)
  {
    ClassStats.Add(stats);
    return Task.CompletedTask;
  }
}

static class RunnerTestHelper
{
  public static async Task WithIsolatedRegistryAsync(Func<Task> body)
  {
    IReadOnlyList<Type> saved = TestRunner.RegisteredTestClasses;
    try
    {
      TestRunner.ClearRegisteredTests();
      await body();
    }
    finally
    {
      TestRunner.ClearRegisteredTests();
      foreach (Type type in saved)
      {
        TestRunner.RegisterTests(type);
      }
    }
  }
}
