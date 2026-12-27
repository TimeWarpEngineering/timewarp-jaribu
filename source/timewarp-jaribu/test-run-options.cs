namespace TimeWarp.Jaribu;

#region Purpose
// Settings shared by test discovery, sink runs, and terminal runs.
#endregion

#region Design
// Each list entry is one literal tag. Null allows the corresponding environment
// variable at depth zero. An empty list explicitly disables that filter.
// FromArgs keeps absent lists null so nested runs and environment defaults
// follow the same rules as options created by hand. CLI tags are literal.
// Terminal applies to terminal runs only. RunfileCoverageOptions applies only to RunAllTests.
#endregion

public sealed record TestRunOptions
{
  public IEnumerable<string>? IncludeTags { get; init; }
  public IEnumerable<string>? ExcludeTags { get; init; }
  public string? ClassNameContains { get; init; }
  public string? MethodNameContains { get; init; }
  public Func<MethodInfo, bool>? MethodPredicate { get; init; }
  public Func<ReportedTestCase, bool>? CasePredicate { get; init; }
  public bool StrictSignatures { get; init; }
  public bool AllowEmpty { get; init; }
  public TautologyOptions? TautologyOptions { get; init; }
  public ITerminal? Terminal { get; init; }
  public RunfileCoverageOptions? RunfileCoverageOptions { get; init; }

  internal bool MatchesClass(Type type) =>
    ClassNameContains is null || type.FullName?.Contains(ClassNameContains, StringComparison.OrdinalIgnoreCase) == true;

  public static TestRunOptions FromArgs(string[] args)
  {
    ArgumentNullException.ThrowIfNull(args);
    List<string>? includeTags = null;
    List<string>? excludeTags = null;
    string? className = null;
    string? methodName = null;
    bool strictSignatures = false;
    bool allowEmpty = false;
    TautologyOptions? tautologyOptions = null;

    int index = 0;
    while (index < args.Length)
    {
      string option = args[index++];
      switch (option)
      {
        case "--filter-tag":
          ReadTags(includeTags ??= [], option);
          break;
        case "--exclude-tag":
          ReadTags(excludeTags ??= [], option);
          break;
        case "--filter-class" when className is null:
          className = ReadValue(option);
          break;
        case "--filter-method" when methodName is null:
          methodName = ReadValue(option);
          break;
        case "--strict-signatures":
          strictSignatures = true;
          break;
        case "--allow-empty":
          allowEmpty = true;
          break;
        case "--per-test-coverage":
          tautologyOptions = CurrentPolicy() with { CollectCoverage = true };
          break;
        case "--prove":
          tautologyOptions = CurrentPolicy() with { Prove = true };
          break;
        case "--strict-tautology":
          tautologyOptions = CurrentPolicy() with { Strict = true };
          break;
        case "--require-claims":
          tautologyOptions = CurrentPolicy() with { RequireClaims = true };
          break;
        default:
          throw new ArgumentException($"Unexpected Jaribu argument '{option}'.", nameof(args));
      }
    }

    return new TestRunOptions
    {
      IncludeTags = includeTags,
      ExcludeTags = excludeTags,
      ClassNameContains = className,
      MethodNameContains = methodName,
      StrictSignatures = strictSignatures,
      AllowEmpty = allowEmpty,
      TautologyOptions = tautologyOptions?.Normalize()
    };

    TautologyOptions CurrentPolicy() => tautologyOptions ?? TautologyOptions.ForRun(null, TestRunner.ActiveRunDepth);

    bool HasValue() => index < args.Length && !args[index].StartsWith("--", StringComparison.Ordinal);

    string ReadValue(string option)
    {
      if (!HasValue() || string.IsNullOrWhiteSpace(args[index]))
      {
        throw new ArgumentException($"Option '{option}' requires a non-empty argument.", nameof(args));
      }

      return args[index++];
    }

    void ReadTags(List<string> tags, string option)
    {
      do
      {
        tags.Add(ReadValue(option));
      }
      while (HasValue());
    }
  }
}
