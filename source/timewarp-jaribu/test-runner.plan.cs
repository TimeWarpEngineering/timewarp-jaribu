namespace TimeWarp.Jaribu;

#region Purpose
// Decide once which cases discovery lists and how the class run handles each one.
#endregion

#region Design
// Attribute errors survive tag misses and take precedence over invalid hooks.
// Skip collapses inputs to one method case even when a bad hook makes it an Error.
// A tag miss counts once per method, before row expansion or the case predicate.
// SetupOnce is a runtime outcome and stays lazy until the first ExecuteCase.
#endregion

public static partial class TestRunner
{
  private closed record class PlannedCase(ReportedTestCase ReportedTestCase);
  private sealed record ExecuteCase(ReportedTestCase ReportedTestCase) : PlannedCase(ReportedTestCase);
  private sealed record SkipCase(ReportedTestCase ReportedTestCase, string Reason) : PlannedCase(ReportedTestCase);
  private sealed record RejectCase(ReportedTestCase ReportedTestCase, TestNodeInfo TestNodeInfo) : PlannedCase(ReportedTestCase);

  private sealed record ClassPlan(
    List<PlannedCase> Cases,
    bool ClassMatches,
    bool HadTests,
    int FilteredCount,
    Exception? HookException);

  private static ClassPlan PlanClass(
    Type type,
    TestRunOptions testRunOptions,
    TagSelection tagSelection,
    ClassMetadata classMetadata,
    JaribuAttributeRead.Rejection? classRejection)
  {
    bool classMatches = classRejection is not null || TestFilter.TagsMatch(type, tagSelection);
    Exception? hookException =
      classMetadata.SetupHookResolveResult.ValidationErrorException ??
      classMetadata.CleanUpHookResolveResult.ValidationErrorException ??
      classMetadata.SetupOnceHookResolveResult.ValidationErrorException ??
      classMetadata.CleanUpOnceHookResolveResult.ValidationErrorException;
    List<PlannedCase> cases = [];
    bool hadTests = false;
    int filteredCount = 0;
    foreach (MethodInfo methodInfo in DiscoverTests(type))
    {
      hadTests = true;
      if (!TestFilter.MethodNameMatches(methodInfo, testRunOptions.MethodNameContains) ||
          testRunOptions.MethodPredicate?.Invoke(methodInfo) == false)
      {
        continue;
      }

      JaribuAttributeRead.Rejection rejection = classRejection.GetValueOrDefault();
      if (classRejection.HasValue || JaribuAttributeRead.TryRejectMethod(methodInfo, out rejection))
      {
        ReportedTestCase methodReportedTestCase = TestCaseIdentity.MethodCase(type, methodInfo);
        if (JaribuAttributeRead.PredicateKeeps(testRunOptions.CasePredicate, methodReportedTestCase))
        {
          cases.Add(new RejectCase(methodReportedTestCase, AttributeRejectionNode(type, methodInfo, rejection)));
        }

        continue;
      }

      if (!classMatches || !TestFilter.TagsMatch(methodInfo, tagSelection))
      {
        filteredCount++;
        continue;
      }

      SkipAttribute? skipAttribute = GetMethodMetadata(methodInfo).CurrentSkipAttribute;
      IReadOnlyList<ReportedTestCase> rows = skipAttribute is null
        ? TestCaseIdentity.ExpandInputs(type, methodInfo)
        : [TestCaseIdentity.MethodCase(type, methodInfo)];
      foreach (ReportedTestCase reportedTestCase in rows)
      {
        if (testRunOptions.CasePredicate?.Invoke(reportedTestCase) == false)
        {
          continue;
        }

        cases.Add(hookException is not null
          ? new RejectCase(reportedTestCase, HookFailureNode(reportedTestCase, hookException, TestNodeState.Error))
          : skipAttribute is not null
            ? new SkipCase(reportedTestCase, skipAttribute.Reason)
            : new ExecuteCase(reportedTestCase));
      }
    }

    return new ClassPlan(cases, classMatches, hadTests, filteredCount, hookException);
  }
}
