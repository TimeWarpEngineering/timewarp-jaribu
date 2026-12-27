#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:include test-runner.runfile-coverage.launch.cs
#:include test-runner.runfile-coverage.fake-dotnet.cs
#:include test-runner.runfile-coverage.manifest.cs
#:include test-runner.runfile-coverage.deterministic.cs
#:include test-runner.runfile-coverage.static.cs

#region Purpose
// Proves the public call and RunAllTests relaunch under dotnet-coverage and fail clearly when the tool is missing.
#endregion

#region Design
// The probe is a separate runfile so a coverage child marker on this suite cannot
// suppress the relaunch under test. JARIBU_COVERAGE_TOOL points at coverage-tool-fake,
// which records the command and runs the runner after `--`.
// The suite process may already be instrumented; the probe launch clears that marker
// and the coverage profiler variables.
// Manifest tests hide PATH and ~/.dotnet/tools, then point `dotnet` at the same fake.
// coverage-muxer-host is a dll launched by the dotnet muxer.
// Probes set JARIBU_FILTER_TAG to blank. A filtered CI leg must not filter the probe.
// A blank value is not a filter.
// why: task 075

// Class tags open the OS-leg gate. A method runs on a leg only when it also
// carries that OS tag. A method tagged only Jaribu stays on the unfiltered leg.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  using System.Globalization;
  using System.Text.RegularExpressions;
  using System.Xml.Linq;
  using TimeWarp.Amuru;

  [TestTag("Jaribu")]
  [TestTag("macos")]
  [TestTag("windows")]
  public partial class RunfileCoverage_Given_
  {
    private const int ProbeTimeoutMilliseconds = 180_000;

    private const string FilterTagVariable = "JARIBU_FILTER_TAG";

    private static readonly SemaphoreSlim SemaphoreSlim = new(1, 1);

    private static string? FakeToolPath;

    private static string? MuxerHostPath;

    [ModuleInitializer]
    internal static void Register() => RegisterTests<RunfileCoverage_Given_>();

    [Timeout(ProbeTimeoutMilliseconds)]
    [Proves(typeof(RunfileCoverage), nameof(RunfileCoverage.TryRelaunchAsync))]
    [TestTag("Jaribu")]
    public static async Task DirectCall_Should_ContinueWhenOffAndReturnTheActiveChildExitCode()
    {
      using ProbeRun probeRun = ProbeRun.Create();
      string tool = await EnsureFakeToolAsync();
      CommandOutput disabledCommandOutput = await RunProbeAsync(probeRun, "direct", tool, probeExit: null, coverageVariable: "0");

      disabledCommandOutput.ExitCode.ShouldBe(7, disabledCommandOutput.Combined);
      File.Exists(probeRun.LogPath).ShouldBeFalse();

      CommandOutput enabledCommandOutput = await RunProbeAsync(
        probeRun,
        "direct",
        tool,
        probeExit: null,
        coverageVariable: "1",
        useResultsVariable: true);

      enabledCommandOutput.ExitCode.ShouldBe(4, enabledCommandOutput.Combined);
      AssertOneLaunch(probeRun);
      AssertActiveChild(probeRun);
    }

    [Timeout(ProbeTimeoutMilliseconds)]
    [KnownTautology("child-process test")]
    [TestTag("Jaribu")]
    public static async Task MissingTool_Should_NameTheInstallCommand()
    {
      using ProbeRun probeRun = ProbeRun.Create();
      string missingTool = Path.Combine(probeRun.Directory, "missing", "dotnet-coverage");
      CommandOutput commandOutput = await RunProbeAsync(probeRun, "api", missingTool, probeExit: null, coverageVariable: "0");

      commandOutput.ExitCode.ShouldBe(1);
      commandOutput.Combined.ShouldContain("dotnet tool install -g dotnet-coverage");
      commandOutput.Combined.ShouldContain("dotnet tool install dotnet-coverage");
      File.Exists(Path.Combine(probeRun.Directory, RunfileCoverageOptions.CoberturaFileName)).ShouldBeFalse();
    }

    [Timeout(ProbeTimeoutMilliseconds)]
    [KnownTautology("child-process test")]
    [TestTag("Jaribu")]
    public static async Task InvalidModuleFilter_Should_FailBeforeLaunch()
    {
      using ProbeRun probeRun = ProbeRun.Create();
      string missingTool = Path.Combine(probeRun.Directory, "missing", "dotnet-coverage");
      CommandOutput commandOutput = await RunProbeAsync(
        probeRun,
        "api",
        missingTool,
        probeExit: null,
        coverageVariable: "0",
        moduleFilter: "[");

      commandOutput.ExitCode.ShouldBe(1);
      commandOutput.Combined.ShouldContain("invalid regex");
      File.Exists(probeRun.LogPath).ShouldBeFalse();
    }

    [Timeout(ProbeTimeoutMilliseconds)]
    [Proves(typeof(RunfileCoverageOptions), nameof(RunfileCoverageOptions.DefaultModuleExcludes))]
    [TestTag("Jaribu")]
    public static async Task Relaunch_Should_CollectCoberturaOnceWithTheDefaultFilter()
    {
      using ProbeRun probeRun = ProbeRun.Create();
      string tool = await EnsureFakeToolAsync();
      CommandOutput commandOutput = await RunProbeAsync(probeRun, "api", tool, probeExit: null, coverageVariable: "0");

      commandOutput.ExitCode.ShouldBe(0);
      AssertOneLaunch(probeRun);
      AssertActiveChild(probeRun);
      string settingsPath = Path.Combine(probeRun.Directory, RunfileCoverageOptions.SettingsFileName);
      string settings = File.ReadAllText(settingsPath);
      foreach (string pattern in RunfileCoverageOptions.DefaultModuleExcludes)
      {
        settings.ShouldContain(pattern);
      }

      settings.ShouldContain("CollectFromChildProcesses");
      settings.ShouldNotContain("EnableStaticManagedInstrumentation");
      AssertRepositorySources(settingsPath);
      string outputPath = Path.Combine(probeRun.Directory, RunfileCoverageOptions.CoberturaFileName);
      AssertCommand(
        ReadCommand(probeRun),
        "collect",
        "-f",
        "cobertura",
        "-o",
        Path.GetFullPath(outputPath),
        "-s",
        Path.GetFullPath(settingsPath),
        "--",
        "dotnet",
        ProbePath(),
        "api",
        probeRun.Directory);
      File.ReadAllText(outputPath).ShouldContain("<coverage");
    }

    [Timeout(ProbeTimeoutMilliseconds)]
    [KnownTautology("child-process test")]
    [TestTag("Jaribu")]
    public static async Task ApiOptions_Should_OverrideResultsDirectoryAndModuleFilter()
    {
      using ProbeRun probeRun = ProbeRun.Create();
      string tool = await EnsureFakeToolAsync();
      CommandOutput commandOutput = await RunProbeAsync(
        probeRun,
        "api",
        tool,
        probeExit: null,
        coverageVariable: "0",
        moduleFilter: @"MyProduct\.dll");

      commandOutput.ExitCode.ShouldBe(0);
      string settingsPath = Path.Combine(probeRun.Directory, RunfileCoverageOptions.SettingsFileName);
      string settings = File.ReadAllText(settingsPath);
      settings.ShouldContain(@"MyProduct\.dll");
      settings.ShouldNotContain(RunfileCoverageOptions.TestsModuleExclude);
      AssertRepositorySources(settingsPath);
    }

    [Timeout(ProbeTimeoutMilliseconds)]
    [KnownTautology("child-process test")]
    [TestTag("Jaribu")]
    public static async Task Environment_Should_OptInAndPropagateTheChildExitCode()
    {
      using ProbeRun probeRun = ProbeRun.Create();
      string tool = await EnsureFakeToolAsync();
      CommandOutput commandOutput = await RunProbeAsync(
        probeRun,
        "env",
        tool,
        probeExit: "4",
        coverageVariable: "1",
        moduleFilter: @"Other\.dll",
        passFilterAsArgument: false,
        useResultsVariable: true);

      commandOutput.ExitCode.ShouldBe(4);
      AssertOneLaunch(probeRun);
      AssertActiveChild(probeRun);
      string settings = File.ReadAllText(Path.Combine(probeRun.Directory, RunfileCoverageOptions.SettingsFileName));
      settings.ShouldContain(@"Other\.dll");
      File.ReadAllText(probeRun.LogPath).ShouldContain(
        Path.Combine(probeRun.Directory, RunfileCoverageOptions.CoberturaFileName));
    }

    [Timeout(ProbeTimeoutMilliseconds)]
    [KnownTautology("child-process test")]
    [TestTag("Jaribu")]
    public static async Task UnsetVariable_Should_RunInProcess()
    {
      using ProbeRun probeRun = ProbeRun.Create();
      string tool = await EnsureFakeToolAsync();
      CommandOutput commandOutput = await RunProbeAsync(probeRun, "off", tool, probeExit: null, coverageVariable: "0");

      commandOutput.ExitCode.ShouldBe(0);
      File.Exists(probeRun.LogPath).ShouldBeFalse();
      File.Exists(Path.Combine(probeRun.Directory, RunfileCoverageOptions.CoberturaFileName)).ShouldBeFalse();
    }

    [Timeout(ProbeTimeoutMilliseconds)]
    [KnownTautology("child-process test")]
    [TestTag("Jaribu")]
    public static async Task EmptyReport_Should_FailTheRun()
    {
      using ProbeRun probeRun = ProbeRun.Create();
      string tool = await EnsureFakeToolAsync();
      CommandOutput commandOutput = await RunProbeAsync(
        probeRun,
        "api",
        tool,
        probeExit: null,
        coverageVariable: "0",
        emptyReport: true);

      commandOutput.ExitCode.ShouldBe(1, commandOutput.Combined);
      commandOutput.Combined.ShouldContain("no classes");
    }
  }
}
