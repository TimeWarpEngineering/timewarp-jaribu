namespace TimeWarp.Jaribu;

#region Purpose
// Public class-run entry points. The core stays in test-runner.class-run.cs.
#endregion

public static partial class TestRunner
{
  public static Task<TestRunStats> RunTestsAsync<T>(
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] ITestResultSink sink,
    string? filterTag = null,
    string? methodNameContains = null,
    Func<MethodInfo, bool>? methodPredicate = null,
    Func<ReportedTestCase, bool>? casePredicate = null,
    bool strictSignatures = false,
    bool allowEmpty = false,
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] TautologyOptions? tautology = null,
    IEnumerable<string>? filterTags = null,
    string? excludeTag = null,
    IEnumerable<string>? excludeTags = null,
    CancellationToken cancellationToken = default) where T : class
  {
    ArgumentNullException.ThrowIfNull(sink);
    return RunTestsAsyncCore(
      typeof(T),
      sink,
      filterTag,
      methodNameContains,
      methodPredicate,
      casePredicate,
      strictSignatures,
      allowEmpty,
      tautology,
      filterTags,
      excludeTag,
      excludeTags,
      cancellationToken);
  }

  public static Task<TestRunStats> RunTestsAsync(
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] Type testClass,
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] ITestResultSink sink,
    string? filterTag = null,
    string? methodNameContains = null,
    Func<MethodInfo, bool>? methodPredicate = null,
    Func<ReportedTestCase, bool>? casePredicate = null,
    bool strictSignatures = false,
    bool allowEmpty = false,
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] TautologyOptions? tautology = null,
    IEnumerable<string>? filterTags = null,
    string? excludeTag = null,
    IEnumerable<string>? excludeTags = null,
    CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(testClass);
    ArgumentNullException.ThrowIfNull(sink);
    return RunTestsAsyncCore(
      testClass,
      sink,
      filterTag,
      methodNameContains,
      methodPredicate,
      casePredicate,
      strictSignatures,
      allowEmpty,
      tautology,
      filterTags,
      excludeTag,
      excludeTags,
      cancellationToken);
  }
}
