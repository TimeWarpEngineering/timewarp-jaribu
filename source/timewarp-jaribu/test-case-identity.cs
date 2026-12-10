namespace TimeWarp.Jaribu;

#region Purpose
// Stable identity for each reported test node, including one node per [Input] row.
#endregion

#region Design
// The ordinal is the metadata-table order of [Input]. The C# compiler writes
// that table in source order. A method with no [Input] keeps {Type.FullName}.{Method}.
// Each row is {Type.FullName}.{Method}[ordinal]. When discovery finds another
// test method of the same name, both uids append the parameter type list.
// Overloaded names are computed once per type: MethodUid and the display name
// both ask, and a volume class asks once per test.
// Argument text uses the invariant culture, quotes strings, and lists array
// elements. A direct CaseUid call with arguments and no ordinal uses that text.
// [Input(null)] is one null argument. [Skip] and a tag miss stay one method-level
// node. EnumerateReportedCases is that list for discovery, those short-circuits,
// and bad once-hook fan-out. ExpandInputs is only the rows that execute.
// DiscoverTestCases reads JARIBU_FILTER_TAG and JARIBU_EXCLUDE_TAG when the
// matching arguments are null and the run depth is 0. Inside a run, null stays off.
// A method whose Jaribu attribute constructor throws is one method-level case.
// The run reports that case as Error, including when the class tag misses.
#endregion

public static class TestCaseIdentity
{
  private static readonly ConcurrentDictionary<Type, FrozenSet<string>> OverloadedNamesByType = new();

  private static readonly FrozenSet<string> EmptyOverloadedNameFrozenSet = [];

  public static string MethodUid([global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] Type testClass, [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] MethodInfo method)
  {
    ArgumentNullException.ThrowIfNull(testClass);
    ArgumentNullException.ThrowIfNull(method);
    string stem = $"{testClass.FullName}.{method.Name}";
    if (!HasDiscoveredOverload(testClass, method))
    {
      return stem;
    }

    return string.Concat(stem, "(", FormatParameterSignature(method), ")");
  }

  public static string InputUid([global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] Type testClass, [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] MethodInfo method, int inputOrdinal)
  {
    string ordinal = inputOrdinal.ToString(CultureInfo.InvariantCulture);
    return $"{MethodUid(testClass, method)}[{ordinal}]";
  }

  public static string CaseUid(
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] Type testClass,
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] MethodInfo method,
    int? inputOrdinal,
    IReadOnlyList<object?>? parameters)
  {
    if (inputOrdinal is int ordinal)
    {
      return InputUid(testClass, method, ordinal);
    }

    if (parameters is { Count: > 0 })
    {
      return $"{MethodUid(testClass, method)}({FormatArgumentList(parameters)})";
    }

    return MethodUid(testClass, method);
  }

  public static string FormatReportedName(
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] Type testClass,
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] MethodInfo method,
    IReadOnlyList<object?>? parameters)
  {
    ArgumentNullException.ThrowIfNull(testClass);
    ArgumentNullException.ThrowIfNull(method);
    return NodeDisplayName(testClass, method, parameters);
  }

  public static string FormatDisplayName(string methodName, IReadOnlyList<object?>? parameters)
  {
    ArgumentException.ThrowIfNullOrEmpty(methodName);
    if (parameters is null || parameters.Count == 0)
    {
      return methodName;
    }

    return $"{methodName}({FormatArgumentList(parameters)})";
  }

  public static IReadOnlyList<ReportedTestCase> ExpandInputs([global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] Type testClass, [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] MethodInfo method)
  {
    ArgumentNullException.ThrowIfNull(testClass);
    ArgumentNullException.ThrowIfNull(method);

    InputAttribute[] inputs = InputRowOrder.Ordered(method);
    if (inputs.Length == 0)
    {
      return [MethodCase(testClass, method)];
    }

    ReportedTestCase[] cases = new ReportedTestCase[inputs.Length];
    for (int ordinal = 0; ordinal < inputs.Length; ordinal++)
    {
      object?[] parameters = inputs[ordinal].Parameters;
      IReadOnlyList<object?>? listed = parameters.Length > 0 ? parameters : null;
      cases[ordinal] = new ReportedTestCase(
        method,
        ordinal,
        InputUid(testClass, method, ordinal),
        FormatReportedName(testClass, method, listed),
        listed);
    }

    return cases;
  }

  public static IReadOnlyList<ReportedTestCase> EnumerateReportedCases(
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] Type testClass,
    [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] MethodInfo method,
    string? filterTag)
  {
    return EnumerateReportedCases(testClass, method, TestFilter.IncludeOnly(filterTag));
  }

  internal static IReadOnlyList<ReportedTestCase> EnumerateReportedCases(
    Type type,
    MethodInfo methodInfo,
    TagSelection tagSelection)
  {
    ArgumentNullException.ThrowIfNull(type);
    ArgumentNullException.ThrowIfNull(methodInfo);

    if (JaribuAttributeRead.TryRejectMethod(methodInfo, out _))
    {
      return [MethodCase(type, methodInfo)];
    }

    if (TestFilter.TagSkipReason(type, methodInfo, tagSelection) is not null ||
        TestRunner.GetMethodMetadata(methodInfo).CurrentSkipAttribute is not null)
    {
      return [MethodCase(type, methodInfo)];
    }

    return ExpandInputs(type, methodInfo);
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
      TestRunner.ActiveRunDepth);
    return TestFilter.SelectReportedCases(
      testClass,
      tagSelection,
      methodNameContains,
      methodPredicate,
      casePredicate);
  }

  internal static ReportedTestCase MethodCase(Type type, MethodInfo methodInfo)
  {
    return new ReportedTestCase(
      methodInfo,
      InputOrdinal: null,
      MethodUid(type, methodInfo),
      FormatReportedName(type, methodInfo, parameters: null),
      Parameters: null);
  }

  private static string NodeDisplayName(
    Type type,
    MethodInfo methodInfo,
    IReadOnlyList<object?>? parameters)
  {
    string name = methodInfo.Name;
    if (HasDiscoveredOverload(type, methodInfo))
    {
      name = string.Concat(name, "(", FormatParameterSignature(methodInfo), ")");
    }

    return FormatDisplayName(name, parameters);
  }

  private static bool HasDiscoveredOverload(Type type, MethodInfo methodInfo)
  {
    FrozenSet<string> overloadedNameFrozenSet = OverloadedNamesByType.GetOrAdd(type, static candidateType =>
    {
      Dictionary<string, int> counts = [];
      foreach (MethodInfo candidateMethodInfo in TestRunner.DiscoverTests(candidateType))
      {
        string candidateName = candidateMethodInfo.Name;
        counts.TryGetValue(candidateName, out int count);
        counts[candidateName] = count + 1;
      }

      List<string>? overloaded = null;
      foreach (KeyValuePair<string, int> nameCountKeyValuePair in counts)
      {
        if (nameCountKeyValuePair.Value < 2)
        {
          continue;
        }

        overloaded ??= [];
        overloaded.Add(nameCountKeyValuePair.Key);
      }

      return overloaded is null ? EmptyOverloadedNameFrozenSet : overloaded.ToFrozenSet(StringComparer.Ordinal);
    });

    return overloadedNameFrozenSet.Contains(methodInfo.Name);
  }

  private static string FormatParameterSignature(MethodInfo methodInfo)
  {
    ParameterInfo[] parameters = methodInfo.GetParameters();
    string[] parts = new string[parameters.Length];
    for (int index = 0; index < parameters.Length; index++)
    {
      parts[index] = FormatParameterType(parameters[index].ParameterType);
    }

    return string.Join(", ", parts);
  }

  private static string FormatParameterType(Type type)
  {
    if (type.IsByRef || type.IsPointer)
    {
      string marker = type.IsByRef ? "&" : "*";
      return string.Concat(FormatParameterType(type.GetElementType()!), marker);
    }

    if (type.IsArray)
    {
      int rank = type.GetArrayRank();
      string commas = rank <= 1 ? string.Empty : new string(',', rank - 1);
      return string.Concat(FormatParameterType(type.GetElementType()!), "[", commas, "]");
    }

    if (type.IsGenericType)
    {
      string definition = type.GetGenericTypeDefinition().FullName ?? type.Name;
      int tick = definition.IndexOf('`', StringComparison.Ordinal);
      if (tick >= 0)
      {
        definition = definition[..tick];
      }

      string arguments = string.Join(", ", type.GetGenericArguments().Select(FormatParameterType));
      return string.Concat(definition, "<", arguments, ">");
    }

    return type.FullName ?? type.Name;
  }

  private static string FormatArgumentList(IReadOnlyList<object?> parameters)
  {
    string[] parts = new string[parameters.Count];
    for (int index = 0; index < parameters.Count; index++)
    {
      parts[index] = FormatArgument(parameters[index]);
    }

    return string.Join(", ", parts);
  }

  private static string FormatArgument(object? value)
  {
    switch (value)
    {
      case null:
        return "null";
      case string text:
        return Quote(text);
      case Array array:
        return FormatArray(array);
      case IFormattable formattable:
        return formattable.ToString(null, CultureInfo.InvariantCulture);
      default:
        return value.ToString() ?? string.Empty;
    }
  }

  private static string FormatArray(Array array)
  {
    string[] parts = new string[array.Length];
    int index = 0;
    foreach (object? item in array)
    {
      parts[index] = FormatArgument(item);
      index++;
    }

    return string.Concat("[", string.Join(", ", parts), "]");
  }

  private static string Quote(string text)
  {
    StringBuilder stringBuilder = new(text.Length + 2);
    stringBuilder.Append('"');
    foreach (char character in text)
    {
      switch (character)
      {
        case '\\':
          stringBuilder.Append("\\\\");
          break;
        case '"':
          stringBuilder.Append("\\\"");
          break;
        case '\r':
          stringBuilder.Append("\\r");
          break;
        case '\n':
          stringBuilder.Append("\\n");
          break;
        case '\t':
          stringBuilder.Append("\\t");
          break;
        default:
          stringBuilder.Append(character);
          break;
      }
    }

    stringBuilder.Append('"');
    return stringBuilder.ToString();
  }
}
