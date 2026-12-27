namespace TimeWarp.Jaribu;

#region Purpose
// Options that enable Cobertura collection in RunAllTests or RunfileCoverage.TryRelaunchAsync.
#endregion

#region Design
// Pass these options to RunAllTests or RunfileCoverage.TryRelaunchAsync
// to opt in, or set JARIBU_COVERAGE=1 when omitting them.
// Results directory and module filter have matching
// environment variables for the environment opt-in. JARIBU_COVERAGE_TOOL
// pins the dotnet-coverage executable. JARIBU_COVERAGE_ACTIVE is the marker
// the relaunch sets on the child so that child does not relaunch again.
// Module patterns match the assembly file name. A runfile cache directory
// such as run-ci-tests keeps product dlls that do not themselves contain tests.
// The settings file includes this repository's project assemblies. Sources match
// the repository directory or the deterministic /_/ prefix. Dependencies stay out.
// JARIBU_COVERAGE_USER_TOOLS replaces ~/.dotnet/tools in the tool search.
// JARIBU_COVERAGE_STATIC selects static instrumentation. A file-based runner
// is built. A compiled host is copied so its loaded assemblies stay intact.
// macOS arm64 and Linux arm use it unless the variable is 0.
#endregion

public sealed record RunfileCoverageOptions
{
  public const string VariableName = "JARIBU_COVERAGE";

  public const string ResultsVariableName = "JARIBU_COVERAGE_RESULTS";

  public const string ModuleFilterVariableName = "JARIBU_COVERAGE_MODULE_FILTER";

  public const string ToolVariableName = "JARIBU_COVERAGE_TOOL";

  public const string UserToolsVariableName = "JARIBU_COVERAGE_USER_TOOLS";

  public const string ActiveVariableName = "JARIBU_COVERAGE_ACTIVE";

  public const string StaticVariableName = "JARIBU_COVERAGE_STATIC";

  public const string DefaultResultsDirectory = "artifacts/coverage";

  public const string CoberturaFileName = "coverage.cobertura.xml";

  public const string SettingsFileName = "coverage.settings.xml";

  public const string TestsModuleExclude = @"(?i)[/\\][^/\\]*tests[^/\\]*\.(dll|exe)$";

  public const string JaribuModuleExclude = @"(?i)[/\\][^/\\]*jaribu[^/\\]*\.(dll|exe)$";

  public const string MsBuildModuleExclude = @"(?i)[/\\][^/\\]*msbuild[^/\\]*\.(dll|exe)$";

  public const string MicrosoftBuildModuleExclude = @"(?i)[/\\][^/\\]*microsoft\.build[^/\\]*\.(dll|exe)$";

  public static IReadOnlyList<string> DefaultModuleExcludes { get; } =
  [
    TestsModuleExclude,
    JaribuModuleExclude,
    MsBuildModuleExclude,
    MicrosoftBuildModuleExclude
  ];

  public string ResultsDirectory { get; init; } = DefaultResultsDirectory;

  public string? ModuleFilter { get; init; }
}
