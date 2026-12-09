#region Purpose
// Runfile coverage relaunch assertions, the dotnet muxer host, and the coverage-tool fake.
#endregion

#region Design
// The fake records the command. A second directory named dotnet points at that
// fake so manifest tests can hide the real dotnet-coverage without hiding the
// SDK that compiles the probe.

// The assertion already ran. A leftover temp directory is not a test failure.
#endregion

namespace TestRunner_;

public partial class RunfileCoverage_Given_
{
    [Timeout(ProbeTimeoutMilliseconds)]
    [KnownTautology("child-process test")]
    [TestTag("Jaribu")]
    [TestTag("windows")]
    public static async Task DotnetMuxer_Should_KeepTheEntryAssemblyOnTheRelaunch()
    {
      using ProbeRun probeRun = ProbeRun.Create();
      string tool = await EnsureFakeToolAsync();
      string host = await EnsureMuxerHostAsync();
      string dotnet = FindDotnet();
      TimeWarp.Amuru.CommandOutput commandOutput = await IsolateCoverage(
          TimeWarp.Amuru.Shell.Builder(dotnet)
            .WithArguments(host, probeRun.Directory)
            .WithWorkingDirectory(FindRepoRoot()),
          probeRun,
          tool)
        .CaptureAsync();

      commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);
      AssertOneLaunch(probeRun);
      AssertActiveChild(probeRun);
      string settingsPath = Path.Combine(probeRun.Directory, RunfileCoverageOptions.SettingsFileName);
      AssertCommand(
        ReadCommand(probeRun),
        "collect",
        "-f",
        "cobertura",
        "-o",
        Path.GetFullPath(Path.Combine(probeRun.Directory, RunfileCoverageOptions.CoberturaFileName)),
        "-s",
        Path.GetFullPath(settingsPath),
        "--",
        dotnet,
        Path.GetFullPath(host),
        probeRun.Directory);
    }

    private static void AssertOneLaunch(ProbeRun probeRun)
    {
      string log = File.ReadAllText(probeRun.LogPath);
      int launches = 0;
      foreach (string line in log.Split('\n'))
      {
        if (line.TrimEnd('\r') == "ARGS")
        {
          launches++;
        }
      }

      launches.ShouldBe(1);
    }

    private static async Task<string> EnsureFakeToolAsync()
    {
      await SemaphoreSlim.WaitAsync();
      try
      {
        if (FakeToolPath is not null && File.Exists(FakeToolPath))
        {
          return FakeToolPath;
        }

        string root = FindRepoRoot();
        string project = Path.Combine(root, "tests", "timewarp-jaribu", "coverage-tool-fake", "coverage-tool-fake.csproj");
        TimeWarp.Amuru.CommandOutput commandOutput = await BuildReleaseAsync(root, project);
        commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);

        string built = Path.Combine(
          root,
          "tests",
          "timewarp-jaribu",
          "coverage-tool-fake",
          "bin",
          "Release",
          "net11.0",
          "coverage-tool-fake");
        if (OperatingSystem.IsWindows())
        {
          built += ".exe";
        }

        File.Exists(built).ShouldBeTrue(commandOutput.Combined);
        FakeToolPath = built;
        FakeDotnetDirectory = LinkFakeDotnet(built);
        return built;
      }
      finally
      {
        SemaphoreSlim.Release();
      }
    }

    private static Task<TimeWarp.Amuru.CommandOutput> BuildReleaseAsync(string root, string project) =>
      TimeWarp.Amuru.DotNet.Build()
        .WithProject(project)
        .WithConfiguration("Release")
        .WithNoLogo()
        .WithWorkingDirectory(root)
        .WithNoValidation()
        .WithTimeout(TimeSpan.FromMinutes(3))
        .CaptureAsync();

    private static Task<TimeWarp.Amuru.CommandOutput> RunProbeAsync(
      ProbeRun probeRun,
      string mode,
      string toolPath,
      string? probeExit,
      string coverageVariable,
      string? moduleFilter = null,
      bool passFilterAsArgument = true,
      bool useResultsVariable = false,
      bool emptyReport = false,
      bool staticInstrumentation = false)
    {
      string root = FindRepoRoot();
      string probe = ProbePath();
      List<string> arguments = ["run", probe, "--", mode, probeRun.Directory];
      if (passFilterAsArgument && moduleFilter is not null)
      {
        arguments.Add(moduleFilter);
      }

      TimeWarp.Amuru.DotNetBuilder dotNetBuilder = TimeWarp.Amuru.DotNet.Builder()
        .WithArguments([.. arguments])
        .WithWorkingDirectory(root)
        .WithEnvironmentVariable(RunfileCoverageOptions.ToolVariableName, toolPath)
        .WithEnvironmentVariable("JARIBU_COVERAGE_FAKE_LOG", probeRun.LogPath)
        .WithEnvironmentVariable(RunfileCoverageOptions.ActiveVariableName, "0")
        .WithEnvironmentVariable(RunfileCoverageOptions.VariableName, coverageVariable)
        .WithEnvironmentVariable("CORECLR_ENABLE_PROFILING", "0")
        .WithEnvironmentVariable("CORECLR_PROFILER", "0")
        .WithEnvironmentVariable("CORECLR_PROFILER_PATH", "0")
        .WithEnvironmentVariable("CORECLR_PROFILER_PATH_32", "0")
        .WithEnvironmentVariable("CORECLR_PROFILER_PATH_64", "0")
        .WithEnvironmentVariable("CORECLR_PROFILER_PATH_ARM64", "0")
        .WithEnvironmentVariable(
          RunfileCoverageOptions.ResultsVariableName,
          useResultsVariable ? probeRun.Directory : "0")
        .WithEnvironmentVariable(
          RunfileCoverageOptions.ModuleFilterVariableName,
          useResultsVariable ? moduleFilter ?? "0" : "0")
        .WithEnvironmentVariable("JARIBU_COVERAGE_PROBE_EXIT", probeExit ?? string.Empty)
        .WithEnvironmentVariable(FilterTagVariable, string.Empty)
        .WithEnvironmentVariable("JARIBU_COVERAGE_FAKE_EMPTY", emptyReport ? "1" : "0")
        .WithEnvironmentVariable(
          RunfileCoverageOptions.StaticVariableName,
          staticInstrumentation ? "1" : "0")
        .WithNoValidation()
        .WithTimeout(TimeSpan.FromMinutes(3));

      return dotNetBuilder.CaptureAsync();
    }

    private static string FindRepoRoot()
    {
      DirectoryInfo? directoryInfo = new(Directory.GetCurrentDirectory());
      while (directoryInfo is not null)
      {
        if (File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-jaribu.slnx")))
        {
          return directoryInfo.FullName;
        }

        directoryInfo = directoryInfo.Parent;
      }

      throw new InvalidOperationException(
        $"Repository root not found from '{Directory.GetCurrentDirectory()}'.");
    }

    private static string ProbePath()
    {
      return Path.Combine(
        FindRepoRoot(),
        "tests",
        "timewarp-jaribu",
        "single-file-tests",
        "core",
        "fixtures",
        "runfile-coverage-probe.cs");
    }

    private static void AssertActiveChild(ProbeRun probeRun)
    {
      File.ReadAllLines(probeRun.LogPath).ShouldContain("ACTIVE=1");
    }

    private static void AssertRepositorySources(string settingsPath)
    {
      System.Xml.Linq.XDocument xDocument = System.Xml.Linq.XDocument.Load(settingsPath);
      System.Collections.Generic.List<string> sources = [];
      foreach (System.Xml.Linq.XElement xElement in xDocument.Descendants("Source"))
      {
        sources.Add(xElement.Value);
      }

      sources.Count.ShouldBe(2);
      string product = Path.Combine(FindRepoRoot(), "source", "timewarp-jaribu", "runfile-coverage.cs");
      bool sawRepository = false;
      bool sawMapped = false;
      foreach (string source in sources)
      {
        System.Text.RegularExpressions.Regex regex = new(
          source,
          System.Text.RegularExpressions.RegexOptions.None,
          TimeSpan.FromSeconds(1));
        if (regex.IsMatch(product))
        {
          sawRepository = true;
          regex.IsMatch("/_/lib/Calc.cs").ShouldBeFalse(source);
          regex.IsMatch("/_/CliWrap/Cli.cs").ShouldBeFalse(source);
          regex.IsMatch("/_/source/timewarp-amuru/core/shell.cs").ShouldBeFalse(source);
          regex.IsMatch(
              "/home/runner/work/timewarp-builder/timewarp-builder/source/timewarp-builder/builder.cs")
            .ShouldBeFalse(source);
        }

        if (regex.IsMatch("/_/lib/Calc.cs"))
        {
          sawMapped = true;
          regex.IsMatch(product).ShouldBeFalse(source);
        }
      }

      sawRepository.ShouldBeTrue(string.Join(" | ", sources));
      sawMapped.ShouldBeTrue(string.Join(" | ", sources));

      System.Collections.Generic.List<string> includes = [];
      foreach (System.Xml.Linq.XElement xElement in xDocument.Descendants("ModulePath"))
      {
        if (xElement.Parent is System.Xml.Linq.XElement parentXElement
          && parentXElement.Name.LocalName == "Include")
        {
          includes.Add(xElement.Value);
        }
      }

      string repo = FindRepoRoot();
      ModuleIncludeMatches(
          includes,
          Path.Combine(repo, "source", "timewarp-jaribu", "bin", "Debug", "net11.0", "timewarp-jaribu.dll"))
        .ShouldBeTrue(string.Join(" | ", includes));
      ModuleIncludeMatches(
          includes,
          "/home/runner/.local/share/dotnet/runfile/hash/bin/debug/timewarp-jaribu.dll")
        .ShouldBeTrue(string.Join(" | ", includes));
      ModuleIncludeMatches(
          includes,
          "/home/runner/.local/share/dotnet/runfile/hash/bin/debug/timewarp-amuru.dll")
        .ShouldBeFalse(string.Join(" | ", includes));
      ModuleIncludeMatches(
          includes,
          "/home/runner/.nuget/packages/cliwrap/3.6.6/lib/net8.0/CliWrap.dll")
        .ShouldBeFalse(string.Join(" | ", includes));
    }

    private static bool ModuleIncludeMatches(System.Collections.Generic.List<string> patterns, string path)
    {
      foreach (string pattern in patterns)
      {
        if (System.Text.RegularExpressions.Regex.IsMatch(
          path,
          pattern,
          System.Text.RegularExpressions.RegexOptions.IgnoreCase,
          TimeSpan.FromSeconds(1)))
        {
          return true;
        }
      }

      return false;
    }

    private static string[] ReadCommand(ProbeRun probeRun)
    {
      return ReadCommand(probeRun.LogPath);
    }

    private static string[] ReadCommand(string logPath)
    {
      string[] lines = File.ReadAllLines(logPath);
      int argsIndex = Array.IndexOf(lines, "ARGS");
      int settingsIndex = Array.IndexOf(lines, "SETTINGS", argsIndex + 1);
      argsIndex.ShouldBeGreaterThanOrEqualTo(0);
      settingsIndex.ShouldBeGreaterThan(argsIndex);
      return lines[(argsIndex + 1)..settingsIndex];
    }

    private static void AssertCommand(string[] actual, params string[] expected)
    {
      actual.Length.ShouldBe(expected.Length, string.Join(Environment.NewLine, actual));
      for (int index = 0; index < expected.Length; index++)
      {
        actual[index].ShouldBe(expected[index], "argument " + index.ToString(CultureInfo.InvariantCulture));
      }
    }

    private static async Task<string> EnsureMuxerHostAsync()
    {
      await SemaphoreSlim.WaitAsync();
      try
      {
        if (MuxerHostPath is not null && File.Exists(MuxerHostPath))
        {
          return MuxerHostPath;
        }

        string root = FindRepoRoot();
        string project = Path.Combine(
          root,
          "tests",
          "timewarp-jaribu",
          "coverage-muxer-host",
          "coverage-muxer-host.csproj");
        TimeWarp.Amuru.CommandOutput commandOutput = await BuildReleaseAsync(root, project);
        commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);

        string built = Path.Combine(
          root,
          "tests",
          "timewarp-jaribu",
          "coverage-muxer-host",
          "bin",
          "Release",
          "net11.0",
          "coverage-muxer-host.dll");
        File.Exists(built).ShouldBeTrue(commandOutput.Combined);
        MuxerHostPath = built;
        return built;
      }
      finally
      {
        SemaphoreSlim.Release();
      }
    }

    private static TimeWarp.Amuru.ShellBuilder IsolateCoverage(
      TimeWarp.Amuru.ShellBuilder shellBuilder,
      ProbeRun probeRun,
      string? toolPath,
      bool staticInstrumentation = false)
    {
      return shellBuilder
        .WithEnvironmentVariable(
          RunfileCoverageOptions.ToolVariableName,
          toolPath ?? string.Empty)
        .WithEnvironmentVariable("JARIBU_COVERAGE_FAKE_LOG", probeRun.LogPath)
        .WithEnvironmentVariable(RunfileCoverageOptions.ActiveVariableName, "0")
        .WithEnvironmentVariable(RunfileCoverageOptions.VariableName, "0")
        .WithEnvironmentVariable("CORECLR_ENABLE_PROFILING", "0")
        .WithEnvironmentVariable("CORECLR_PROFILER", "0")
        .WithEnvironmentVariable("CORECLR_PROFILER_PATH", "0")
        .WithEnvironmentVariable("CORECLR_PROFILER_PATH_32", "0")
        .WithEnvironmentVariable("CORECLR_PROFILER_PATH_64", "0")
        .WithEnvironmentVariable("CORECLR_PROFILER_PATH_ARM64", "0")
        .WithEnvironmentVariable(
          RunfileCoverageOptions.StaticVariableName,
          staticInstrumentation ? "1" : "0")
        .WithEnvironmentVariable(FilterTagVariable, string.Empty)
        .WithNoValidation()
        .WithTimeout(TimeSpan.FromMinutes(3));
    }

    private sealed class ProbeRun : IDisposable
    {
      private ProbeRun(string directory)
      {
        Directory = directory;
        LogPath = Path.Combine(directory, "launch.log");
      }

      public string Directory { get; }

      public string LogPath { get; }

      public static ProbeRun Create()
      {
        string directory = Path.Combine(Path.GetTempPath(), "jaribu-coverage-" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(directory);
        return new ProbeRun(directory);
      }

      public void Dispose()
      {
        try
        {
          System.IO.Directory.Delete(Directory, recursive: true);
        }
        catch (IOException)
        {
        }
      }
    }
}
