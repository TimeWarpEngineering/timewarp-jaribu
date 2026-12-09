namespace TimeWarp.Jaribu;

#region Purpose
// Opt-in switches for per-test coverage, prove mode, and strict tautology failures.
#endregion

#region Design
// A normal run leaves every switch off. Prove mode implies coverage, because a
// claim with no hits still has to be scored. Strict mode implies coverage so a
// zero-coverage test can fail. Require-claims does not by itself break members.
// Environment variables and assembly markers from MSBuild are read by Resolve.
// A nested runner call does not read them again. The outer run passes options
// explicitly, and a null argument inside a run stays off.
#endregion

public sealed record TautologyOptions(
  bool CollectCoverage = false,
  bool Prove = false,
  bool Strict = false,
  bool RequireClaims = false)
{
  public const string CoverageVariableName = "JARIBU_PER_TEST_COVERAGE";

  public const string ProveVariableName = "JARIBU_PROVE";

  public const string StrictVariableName = "JARIBU_STRICT_TAUTOLOGY";

  public const string RequireClaimsVariableName = "JARIBU_REQUIRE_CLAIMS";

  [global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")]
  public static TautologyOptions Off { get; } = new();

  public bool Enabled => CollectCoverage || Prove || Strict || RequireClaims;

  public TautologyOptions Normalize()
  {
    if (!Enabled)
    {
      return Off;
    }

    return this with { CollectCoverage = true };
  }

  public static TautologyOptions Resolve()
  {
    bool coverage = Flag(CoverageVariableName) || HasAttribute<PerTestCoverageAttribute>();
    bool prove = Flag(ProveVariableName);
    bool strict = Flag(StrictVariableName) || HasAttribute<StrictTautologyAttribute>();
    bool require = Flag(RequireClaimsVariableName) || HasAttribute<RequireClaimsAttribute>();
    return new TautologyOptions(coverage, prove, strict, require).Normalize();
  }

  internal static TautologyOptions ForRun(TautologyOptions? tautologyOptions, int depth)
  {
    if (tautologyOptions is not null)
    {
      return tautologyOptions.Normalize();
    }

    if (depth > 0)
    {
      return Off;
    }

    return Resolve();
  }

  private static bool Flag(string name)
  {
    string? value = Environment.GetEnvironmentVariable(name);
    return value is "1" or "true" or "True";
  }

  private static bool HasAttribute<T>() where T : Attribute
  {
    Assembly? assembly = Assembly.GetEntryAssembly();
    if (assembly is null)
    {
      return false;
    }

    try
    {
      return assembly.GetCustomAttributes(typeof(T), inherit: false).Length > 0;
    }
    catch (Exception exception) when (exception is FileNotFoundException
      or FileLoadException
      or TypeLoadException
      or BadImageFormatException)
    {
      return false;
    }
  }
}
