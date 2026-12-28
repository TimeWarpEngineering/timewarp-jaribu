namespace TimeWarp.Jaribu;

#region Purpose
// One node that discovery and a normal run both agree to report for a test method.
#endregion

public readonly record struct ReportedTestCase(
  [global::TimeWarp.SourceGenerators.TypeStemIdentifier("Shipped name")] MethodInfo Method,
  int? InputOrdinal,
  string Uid,
  string DisplayName,
  IReadOnlyList<object?>? Parameters)
{
  public object?[] ToParameterArray() => Parameters is null ? [] : [.. Parameters];
}
