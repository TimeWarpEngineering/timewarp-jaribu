namespace TimeWarp.Jaribu.TestingPlatform;

#region Purpose
// Turns one reported case into the path and property bag TreeNodeFilter expects.
#endregion

#region Design
// The path is /Assembly/Namespace/Type/Method. Assembly is the simple name.
// Type keeps nested names with '+' and drops the namespace, matching the
// method-identifier property. A slash inside a segment is percent-encoded so
// it cannot open another level. '+' stays literal because filters write it that way.
// The bag carries TestTag for each class and method tag. TestTag exists only
// in the filter bag; MtpSink does not publish it. jaribu.parameter.N uses the
// same key prefix and the same MtpNodeMetadata text MtpSink publishes.
// Property filters read only TestMetadataProperty. NopFilter and the uid list
// stay on this switch so an unrecognized filter fails the request instead of
// running every case. A uid list matches by ordinal equality on the reported
// uid. An empty list matches nothing. That compare stays in this assembly.
#endregion

internal static class MtpTreeFilter
{
  public const string TestTagKey = "TestTag";

  public const string ParameterKeyPrefix = "jaribu.parameter.";

  public static bool Matches(Type type, ReportedTestCase reportedTestCase, ITestExecutionFilter testExecutionFilter)
  {
    ArgumentNullException.ThrowIfNull(type);
    ArgumentNullException.ThrowIfNull(testExecutionFilter);

#pragma warning disable TPEXP // TreeNodeFilter is experimental
    return testExecutionFilter switch
    {
      NopFilter => true,
      TestNodeUidListFilter testNodeUidListFilter =>
        testNodeUidListFilter.TestNodeUids.Any(testNodeUid => string.Equals(testNodeUid.Value, reportedTestCase.Uid, StringComparison.Ordinal)),
      TreeNodeFilter treeNodeFilter =>
        treeNodeFilter.MatchesFilter(BuildPath(type, reportedTestCase.Method), BuildProperties(type, reportedTestCase)),
      _ => throw new NotSupportedException(
        $"Unsupported MTP filter type '{testExecutionFilter.GetType().FullName}'.")
    };
#pragma warning restore TPEXP
  }

  public static string BuildPath(Type type, MethodInfo methodInfo)
  {
    ArgumentNullException.ThrowIfNull(type);
    ArgumentNullException.ThrowIfNull(methodInfo);

    string assemblyName = type.Assembly.GetName().Name ?? string.Empty;
    string namespaceName = type.Namespace ?? string.Empty;
    return string.Concat(
      "/",
      EncodeSegment(assemblyName),
      "/",
      EncodeSegment(namespaceName),
      "/",
      EncodeSegment(MtpNodeMetadata.MetadataTypeName(type)),
      "/",
      EncodeSegment(methodInfo.Name));
  }

  public static PropertyBag BuildProperties(Type type, ReportedTestCase reportedTestCase)
  {
    ArgumentNullException.ThrowIfNull(type);

    PropertyBag propertyBag = new();
    AddTags(propertyBag, type);
    AddTags(propertyBag, reportedTestCase.Method);

    IReadOnlyList<object?>? parameters = reportedTestCase.Parameters;
    if (parameters is not { Count: > 0 })
    {
      return propertyBag;
    }

    for (int index = 0; index < parameters.Count; index++)
    {
      string key = string.Concat(
        ParameterKeyPrefix,
        index.ToString(CultureInfo.InvariantCulture));
      propertyBag.Add(new TestMetadataProperty(key, MtpNodeMetadata.FormatParameter(parameters[index])));
    }

    return propertyBag;
  }

  private static void AddTags(PropertyBag propertyBag, MemberInfo memberInfo)
  {
    foreach (TestTagAttribute testTagAttribute in memberInfo.GetCustomAttributes<TestTagAttribute>())
    {
      if (string.IsNullOrEmpty(testTagAttribute.Tag))
      {
        continue;
      }

      propertyBag.Add(new TestMetadataProperty(TestTagKey, testTagAttribute.Tag));
    }
  }

  private static string EncodeSegment(string segment)
  {
    if (segment.IndexOf('/', StringComparison.Ordinal) < 0)
    {
      return segment;
    }

    return segment.Replace("/", "%2F", StringComparison.Ordinal);
  }
}
