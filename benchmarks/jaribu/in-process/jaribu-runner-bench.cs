#region Purpose
// Times TestRunner.RunTestsAsync through NullSink, without a process launch or the terminal table.
#endregion

#region Design
// The fixture benchmark opens one host session so the session fixture
// is created once across the 100 classes, matching
// RunAllTests. Other benchmarks time a single class. Counts come from the generator spec.
#endregion

namespace Jaribu.InProcess;

internal static class JaribuRunnerBench
{
  internal static async Task FixturesAsync(string prefix, int classes, int casesPerClass)
  {
    TestSession testSession = TestRunner.BeginTestSession();
    await using System.Runtime.CompilerServices.ConfiguredAsyncDisposable configuredAsyncDisposable = testSession.ConfigureAwait(false);
    Assembly assembly = typeof(JaribuRunnerBench).Assembly;
    for (int index = 0; index < classes; index++)
    {
      string name = "Jaribu.Benchmarks." + prefix + index.ToString("000", CultureInfo.InvariantCulture);
      Type? type = assembly.GetType(name, throwOnError: true);
      await RunAsync(type!, casesPerClass).ConfigureAwait(false);
    }
  }

  internal static async Task RunAsync<T>(int expected) where T : class
  {
    await RunAsync(typeof(T), expected).ConfigureAwait(false);
  }

  private static async Task RunAsync(Type type, int expected)
  {
    TestRunStats testRunStats = await TestRunner.RunTestsAsync(type, NullSink.Instance).ConfigureAwait(false);
    if (!testRunStats.Success || testRunStats.PassedCount != expected)
    {
      throw new InvalidOperationException(
        type.Name + " passed " + testRunStats.PassedCount.ToString(CultureInfo.InvariantCulture)
        + " failed " + testRunStats.FailedCount.ToString(CultureInfo.InvariantCulture)
        + ", expected " + expected.ToString(CultureInfo.InvariantCulture));
    }
  }
}
