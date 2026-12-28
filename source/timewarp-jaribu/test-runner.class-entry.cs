namespace TimeWarp.Jaribu;

#region Purpose
// Public class-run entry points. The core stays in test-runner.class-run.cs.
#endregion

public static partial class TestRunner
{
  public static Task<TestRunStats> RunTestsAsync<T>(
    [global::TimeWarp.SourceGenerators.TypeStemIdentifier("Shipped name")] ITestResultSink sink,
    TestRunOptions? testRunOptions = null,
    CancellationToken cancellationToken = default) where T : class
  {
    return RunTestsAsync(typeof(T), sink, testRunOptions, cancellationToken);
  }

  public static Task<TestRunStats> RunTestsAsync(
    [global::TimeWarp.SourceGenerators.TypeStemIdentifier("Shipped name")] Type testClass,
    [global::TimeWarp.SourceGenerators.TypeStemIdentifier("Shipped name")] ITestResultSink sink,
    TestRunOptions? testRunOptions = null,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(testClass);
    ArgumentNullException.ThrowIfNull(sink);
    testRunOptions ??= new();
    return RunTestsAsyncCore(
      testClass,
      sink,
      testRunOptions,
      TestFilter.Resolve(testRunOptions, ActiveRunDepth),
      cancellationToken);
  }
}
