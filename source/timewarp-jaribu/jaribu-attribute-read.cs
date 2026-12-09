#region Purpose
// Turns a Jaribu attribute constructor rejection into a named failure the runner can report.
#endregion

#region Design
// The runner caches the first read of each member. ArgumentException covers a
// null argument and a non-positive Timeout. CustomAttributeFormatException covers
// a blob the runtime cannot decode. Other exceptions are not an attribute
// rejection and still propagate, and that read is not cached. A cached rejection
// is the same exception the constructor threw. The run reports one Error node
// per method and keeps the process up.
#endregion

namespace TimeWarp.Jaribu;

internal static class JaribuAttributeRead
{
  internal readonly record struct Rejection(string AttributeName, string Target, Exception Exception)
  {
    public string Message =>
      $"{AttributeName} rejected {Target}: {Exception.GetType().Name}: {Exception.Message}";
  }

  internal static bool TryRejectMethod(MethodInfo methodInfo, out Rejection rejection)
  {
    ArgumentNullException.ThrowIfNull(methodInfo);
    return TestRunner.GetMethodMetadata(methodInfo).TryReject(out rejection);
  }

  internal static bool TryRejectClass(Type type, out Rejection rejection)
  {
    ArgumentNullException.ThrowIfNull(type);
    return TestRunner.GetClassMetadata(type).TryReject(out rejection);
  }

  internal static bool PredicateKeeps(
    Func<ReportedTestCase, bool>? casePredicate,
    ReportedTestCase reportedTestCase)
  {
    if (casePredicate is null)
    {
      return true;
    }

    try
    {
      return casePredicate(reportedTestCase);
    }
    catch (Exception exception) when (exception is ArgumentException or CustomAttributeFormatException)
    {
      return true;
    }
  }

}
