namespace TimeWarp.Jaribu;

#region Purpose
// Lists test methods and reported cases, and applies an optional per-case predicate.
#endregion

#region Design
// DiscoverTestCases reads JARIBU_FILTER_TAG and JARIBU_EXCLUDE_TAG when the
// matching arguments are null and the run depth is 0. Inside a run, null stays off.
#endregion

public static partial class TestRunner
{
  public static IEnumerable<MethodInfo> DiscoverTests([global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] Type testClass)
  {
    ArgumentNullException.ThrowIfNull(testClass);

    return testClass
      .GetMethods(BindingFlags.Public | BindingFlags.Static)
      .Where(methodInfo =>
        methodInfo.IsPublic &&
        methodInfo.IsStatic &&
        methodInfo.ReturnType == typeof(Task) &&
        !methodInfo.IsGenericMethodDefinition &&
        !IsHookName(methodInfo.Name));
  }

  public static IEnumerable<ReportedTestCase> DiscoverTestCases(
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] Type testClass,
    string? filterTag = null,
    string? methodNameContains = null,
    Func<MethodInfo, bool>? methodPredicate = null,
    Func<ReportedTestCase, bool>? casePredicate = null,
    IEnumerable<string>? filterTags = null,
    string? excludeTag = null,
    IEnumerable<string>? excludeTags = null)
  {
    ArgumentNullException.ThrowIfNull(testClass);
    TagSelection tagSelection = TestFilter.Resolve(
      filterTag,
      filterTags,
      excludeTag,
      excludeTags,
      ActiveRunDepth);
    return TestFilter.SelectReportedCases(
      testClass,
      tagSelection,
      methodNameContains,
      methodPredicate,
      casePredicate);
  }

  private static List<ReportedTestCase> SelectCases(
    IReadOnlyList<ReportedTestCase> cases,
    Func<ReportedTestCase, bool>? casePredicate)
  {
    if (casePredicate is null)
    {
      return [.. cases];
    }

    return [.. cases.Where(casePredicate)];
  }
}
