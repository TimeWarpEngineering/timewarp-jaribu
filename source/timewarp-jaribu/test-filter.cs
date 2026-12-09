namespace TimeWarp.Jaribu;

#region Purpose
// One filter for class tags, method tags, and method name, shared by discovery and the class run.
#endregion

#region Design
// Include and exclude are resolved once per class run. A null argument on a
// side reads that side's environment only when the run depth is 0, the same
// moment tautology options decide. Inside a run, null stays off and does not
// inherit the outer filter. A non-null argument suppresses that side's
// environment read. filterTag and excludeTag are each one tag, including a
// value that contains a comma. filterTags and excludeTags add more tags, and
// each entry is one tag. JARIBU_FILTER_TAG and JARIBU_EXCLUDE_TAG are comma
// lists: split, trim, drop blanks, and keep the first spelling of a repeat.
// A blank explicit value adds nothing. Comparison is ordinal ignore-case
// through Normalize, and tags include inherited attributes.
// A member with no tags matches any include filter. A member with tags
// matches include when any of its tags equals any include tag. Exclude is
// applied after include. A class or method that carries any exclude tag is
// skipped. The message names the first matching exclude tag in filter order,
// and a class match is named before a method match.
// A class include miss and a class exclude both contribute one method-level
// Skipped node and do not expand [Input] rows. The include message is
// No matching tag 'ci' or No matching tag 'ci', 'smoke'. The exclude message
// is excluded by tag "slow".
// Method-name filters and a caller's case predicate omit non-matches and do
// not emit Skipped nodes. The MTP adapter does not call this type. It passes
// the raw tag lists, or null, into the public discovery and run methods.
// [Skip] stays a Skipped node. Its reason is the attribute text.
// SkippedNode is the factory for those short-circuit nodes.
// A class or method whose Jaribu attribute constructor throws is one
// method-level case. This filter does not decide the Error state.
// The runner reports that case as Error. A class tag miss does not
// turn it into Skipped.
// RunSingleTestAsync keeps its own node because that call measures duration
// and keeps the caller's parameters.
#endregion

internal static class TestFilter
{
  internal const string EnvironmentVariableName = "JARIBU_FILTER_TAG";

  internal const string ExcludeEnvironmentVariableName = "JARIBU_EXCLUDE_TAG";

  public static string? Normalize(string? value)
  {
    if (string.IsNullOrWhiteSpace(value))
    {
      return null;
    }

    return value.Trim();
  }

  public static TagSelection Resolve(
    string? filterTag,
    IEnumerable<string>? filterTags,
    string? excludeTag,
    IEnumerable<string>? excludeTags,
    int depth)
  {
    IReadOnlyList<string> include = ResolveSide(filterTag, filterTags, EnvironmentVariableName, depth);
    IReadOnlyList<string> exclude = ResolveSide(excludeTag, excludeTags, ExcludeEnvironmentVariableName, depth);
    return new TagSelection(include, exclude);
  }

  public static TagSelection IncludeOnly(string? filterTag)
  {
    string? tag = Normalize(filterTag);
    if (tag is null)
    {
      return TagSelection.NoneTagSelection;
    }

    return new TagSelection([tag], []);
  }

  public static string? ClassSkipReason(Type type, TagSelection tagSelection)
  {
    ArgumentNullException.ThrowIfNull(type);
    if (!IncludeMatches(type, tagSelection))
    {
      return TagMissMessage(tagSelection.Include);
    }

    string? excluded = FirstExclude(type, tagSelection);
    if (excluded is not null)
    {
      return ExcludeMessage(excluded);
    }

    return null;
  }

  public static string? TagSkipReason(Type type, MethodInfo methodInfo, TagSelection tagSelection)
  {
    ArgumentNullException.ThrowIfNull(type);
    ArgumentNullException.ThrowIfNull(methodInfo);
    if (!IncludeMatches(type, tagSelection) || !IncludeMatches(methodInfo, tagSelection))
    {
      return TagMissMessage(tagSelection.Include);
    }

    string? classExclude = FirstExclude(type, tagSelection);
    if (classExclude is not null)
    {
      return ExcludeMessage(classExclude);
    }

    string? methodExclude = FirstExclude(methodInfo, tagSelection);
    if (methodExclude is not null)
    {
      return ExcludeMessage(methodExclude);
    }

    return null;
  }

  public static string TagMissMessage(string filterTag)
  {
    ArgumentException.ThrowIfNullOrEmpty(filterTag);
    return TagMissMessage((IReadOnlyList<string>)[filterTag]);
  }

  public static string TagMissMessage(IReadOnlyList<string> filterTags)
  {
    ArgumentNullException.ThrowIfNull(filterTags);
    if (filterTags.Count == 0)
    {
      throw new ArgumentException("An include miss names at least one tag.", nameof(filterTags));
    }

    return $"No matching tag '{string.Join("', '", filterTags)}'";
  }

  public static string ExcludeMessage(string filterTag)
  {
    ArgumentException.ThrowIfNullOrEmpty(filterTag);
    return $"excluded by tag \"{filterTag}\"";
  }

  public static bool MethodNameMatches(MethodInfo methodInfo, string? methodNameContains)
  {
    ArgumentNullException.ThrowIfNull(methodInfo);
    if (methodNameContains is null)
    {
      return true;
    }

    return methodInfo.Name.Contains(methodNameContains, StringComparison.OrdinalIgnoreCase);
  }

  public static IEnumerable<ReportedTestCase> SelectReportedCases(
    Type type,
    TagSelection tagSelection,
    string? methodNameContains = null,
    Func<MethodInfo, bool>? methodPredicate = null,
    Func<ReportedTestCase, bool>? casePredicate = null)
  {
    ArgumentNullException.ThrowIfNull(type);

    if (JaribuAttributeRead.TryRejectClass(type, out _))
    {
      foreach (MethodInfo methodInfo in TestRunner.DiscoverTests(type))
      {
        if (!MethodNameMatches(methodInfo, methodNameContains))
        {
          continue;
        }

        if (methodPredicate is not null && !methodPredicate(methodInfo))
        {
          continue;
        }

        ReportedTestCase reportedTestCase = TestCaseIdentity.MethodCase(type, methodInfo);
        if (!JaribuAttributeRead.PredicateKeeps(casePredicate, reportedTestCase))
        {
          continue;
        }

        yield return reportedTestCase;
      }

      yield break;
    }

    foreach (MethodInfo methodInfo in TestRunner.DiscoverTests(type))
    {
      if (!MethodNameMatches(methodInfo, methodNameContains))
      {
        continue;
      }

      if (methodPredicate is not null && !methodPredicate(methodInfo))
      {
        continue;
      }

      if (JaribuAttributeRead.TryRejectMethod(methodInfo, out _))
      {
        ReportedTestCase reportedTestCase = TestCaseIdentity.MethodCase(type, methodInfo);
        if (!JaribuAttributeRead.PredicateKeeps(casePredicate, reportedTestCase))
        {
          continue;
        }

        yield return reportedTestCase;
        continue;
      }

      foreach (ReportedTestCase reportedTestCase in TestCaseIdentity.EnumerateReportedCases(type, methodInfo, tagSelection))
      {
        if (casePredicate is not null && !casePredicate(reportedTestCase))
        {
          continue;
        }

        yield return reportedTestCase;
      }
    }
  }

  public static TestNodeInfo SkippedNode(ReportedTestCase reportedTestCase, string? message)
  {
    DateTimeOffset stamp = DateTimeOffset.UtcNow;
    return new TestNodeInfo(
      reportedTestCase.Uid,
      reportedTestCase.DisplayName,
      TestNodeState.Skipped,
      TimeSpan.Zero,
      Exception: null,
      message,
      Parameters: null,
      Method: reportedTestCase.Method,
      StartTime: stamp,
      EndTime: stamp);
  }

  private static List<string> ResolveSide(
    string? single,
    IEnumerable<string>? many,
    string environmentVariable,
    int depth)
  {
    if (single is null && many is null)
    {
      if (depth > 0)
      {
        return [];
      }

      return ReadEnvironmentList(environmentVariable);
    }

    List<string> tags = [];
    AddTag(tags, single);
    if (many is not null)
    {
      foreach (string tag in many)
      {
        AddTag(tags, tag);
      }
    }

    return tags;
  }

  private static List<string> ReadEnvironmentList(string variableName)
  {
    string? raw = Environment.GetEnvironmentVariable(variableName);
    if (string.IsNullOrWhiteSpace(raw))
    {
      return [];
    }

    List<string> tags = [];
    foreach (string part in raw.Split(','))
    {
      AddTag(tags, part);
    }

    return tags;
  }

  private static void AddTag(List<string> tags, string? value)
  {
    string? normalized = Normalize(value);
    if (normalized is null)
    {
      return;
    }

    foreach (string existing in tags)
    {
      if (existing.Equals(normalized, StringComparison.OrdinalIgnoreCase))
      {
        return;
      }
    }

    tags.Add(normalized);
  }

  private static bool IncludeMatches(MemberInfo memberInfo, TagSelection tagSelection)
  {
    if (tagSelection.Include.Count == 0)
    {
      return true;
    }

    string[] tags = MemberTags(memberInfo);
    if (tags.Length == 0)
    {
      return true;
    }

    foreach (string tag in tags)
    {
      foreach (string filter in tagSelection.Include)
      {
        if (tag.Equals(filter, StringComparison.OrdinalIgnoreCase))
        {
          return true;
        }
      }
    }

    return false;
  }

  private static string? FirstExclude(MemberInfo memberInfo, TagSelection tagSelection)
  {
    if (tagSelection.Exclude.Count == 0)
    {
      return null;
    }

    string[] tags = MemberTags(memberInfo);
    foreach (string filter in tagSelection.Exclude)
    {
      foreach (string tag in tags)
      {
        if (tag.Equals(filter, StringComparison.OrdinalIgnoreCase))
        {
          return filter;
        }
      }
    }

    return null;
  }

  private static string[] MemberTags(MemberInfo memberInfo)
  {
    return memberInfo switch
    {
      Type type => TestRunner.GetClassMetadata(type).Tags(),
      MethodInfo methodInfo => TestRunner.GetMethodMetadata(methodInfo).Tags(),
      _ => throw new ArgumentException("Tag filters apply to classes and methods.", nameof(memberInfo))
    };
  }
}

internal readonly struct TagSelection
{
  public static TagSelection NoneTagSelection { get; } = new([], []);

  public TagSelection(IReadOnlyList<string> include, IReadOnlyList<string> exclude)
  {
    ArgumentNullException.ThrowIfNull(include);
    ArgumentNullException.ThrowIfNull(exclude);
    Include = include;
    Exclude = exclude;
  }

  public IReadOnlyList<string> Include { get; }

  public IReadOnlyList<string> Exclude { get; }

  public string? IncludeLabel =>
    Include.Count switch
    {
      0 => null,
      1 => Include[0],
      _ => string.Join(", ", Include)
    };
}
