namespace TimeWarp.Jaribu;

#region Purpose
// Lists test methods and reported cases, and applies an optional per-case predicate.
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
        methodInfo.Name is not "CleanUp" and not "Setup" and not "SetupOnce" and not "CleanUpOnce");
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
    return TestCaseIdentity.DiscoverTestCases(
      testClass,
      filterTag,
      methodNameContains,
      methodPredicate,
      casePredicate,
      filterTags,
      excludeTag,
      excludeTags);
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
