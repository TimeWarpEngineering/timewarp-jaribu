namespace TimeWarp.Jaribu;

#region Purpose
// Lists test methods and reported cases, and applies an optional per-case predicate.
#endregion

#region Design
// Only tests declared on the selected class run. Base-class tests are reported as
// near-misses on derived classes. Lifecycle hooks still resolve through the hierarchy.
// DiscoverTestCases reads JARIBU_FILTER_TAG and JARIBU_EXCLUDE_TAG when the
// matching arguments are null and the run depth is 0. Inside a run, null stays off.
#endregion

public static partial class TestRunner
{
  public static IEnumerable<MethodInfo> DiscoverTests([global::TimeWarp.SourceGenerators.TypeStemIdentifier("Shipped name")] Type testClass)
  {
    ArgumentNullException.ThrowIfNull(testClass);

    return testClass
      .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
      .Where(methodInfo =>
        methodInfo.IsPublic &&
        methodInfo.IsStatic &&
        methodInfo.ReturnType == typeof(Task) &&
        !methodInfo.IsGenericMethodDefinition &&
        !IsHookName(methodInfo.Name));
  }

  public static IEnumerable<ReportedTestCase> DiscoverTestCases(
    [global::TimeWarp.SourceGenerators.TypeStemIdentifier("Shipped name")] Type testClass,
    TestRunOptions? testRunOptions = null)
  {
    ArgumentNullException.ThrowIfNull(testClass);
    testRunOptions ??= new();
    if (!testRunOptions.MatchesClass(testClass))
    {
      return [];
    }

    ClassMetadata classMetadata = GetClassMetadata(testClass);
    ClassPlan classPlan = PlanClass(
      testClass,
      testRunOptions,
      TestFilter.Resolve(testRunOptions, ActiveRunDepth),
      classMetadata,
      classMetadata.TryReject(out JaribuAttributeRead.Rejection rejection) ? rejection : null);
    return classPlan.Cases.Select(plannedCase => plannedCase.ReportedTestCase);
  }
}
