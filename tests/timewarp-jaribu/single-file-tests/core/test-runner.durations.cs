#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:include ../../../../tools/dev-cli/endpoints/slow-tests-report.cs

#region Purpose
// Proves the runner writes one durations file per outermost run.
#endregion

#region Design
// The file is written when the outermost run returns, so this test cannot
// read a file produced by its own suite. A child process runs the probe.
// multi covers both classes. single covers one class and the default path.
// A directory JARIBU_DURATIONS_PATH writes there when the working directory
// is somewhere else. JARIBU_DURATIONS=0 writes nothing. A skipped row has
// outcome skipped and a null duration. nested runs inner runners, including
// concurrent ones, and the file keeps only the outer rows.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  using DevCli.Commands;
  using TimeWarp.Amuru;

  [TestTag("Jaribu")]
  public class Durations_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Durations_Given_>();

    [KnownTautology("child process asserts the durations file")]
    public static async Task MultiFile_Should_RecordEveryCaseAndLeaveSkippedUntimed()
    {
      using DurationsWorkspace durationsWorkspace = new();
      string path = Path.Combine(durationsWorkspace.Root, "durations.json");
      CommandOutput commandOutput = await LaunchAsync("multi", path, optOut: false, workingDirectory: FindRepoRoot());
      commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);
      File.Exists(path).ShouldBeTrue(commandOutput.Combined);

      IReadOnlyList<DurationRow> records = SlowTestReport.Read(File.ReadAllText(path));
      records.Count.ShouldBe(6);
      DurationRow passedDurationRow = One(records, "Should_Pass", caseIndex: null);
      passedDurationRow.Outcome.ShouldBe("passed");
      passedDurationRow.DurationMilliseconds.ShouldNotBeNull();
      passedDurationRow.Tags.ShouldBe(["Suite", "Fast"]);

      DurationRow skippedDurationRow = One(records, "Should_Skip", caseIndex: null);
      skippedDurationRow.Outcome.ShouldBe("skipped");
      skippedDurationRow.DurationMilliseconds.ShouldBeNull();
      skippedDurationRow.Tags.ShouldBe(["Suite"]);

      DurationRow runtimeSkippedDurationRow = One(records, "Should_SkipAtRuntime", caseIndex: null);
      runtimeSkippedDurationRow.Outcome.ShouldBe("skipped");
      runtimeSkippedDurationRow.DurationMilliseconds.ShouldBeNull();

      DurationRow firstDurationRow = One(records, "Should_Echo", caseIndex: 0);
      firstDurationRow.Arguments.ShouldBe("\"one\"");
      firstDurationRow.Outcome.ShouldBe("passed");
      DurationRow secondDurationRow = One(records, "Should_Echo", caseIndex: 1);
      secondDurationRow.Arguments.ShouldBe("\"two\"");
      One(records, "Should_AlsoPass", caseIndex: null).Tags.ShouldBeEmpty();
    }

    [KnownTautology("child process asserts the durations file")]
    public static async Task NestedRun_Should_RecordOnlyTheOuterCases()
    {
      using DurationsWorkspace durationsWorkspace = new();
      string path = Path.Combine(durationsWorkspace.Root, "durations.json");
      CommandOutput commandOutput = await LaunchAsync("nested", path, optOut: false, workingDirectory: FindRepoRoot());
      commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);
      IReadOnlyList<DurationRow> records = SlowTestReport.Read(File.ReadAllText(path));
      records.Count.ShouldBe(3);
      One(records, "Should_RunNested", caseIndex: null).Outcome.ShouldBe("passed");
      One(records, "Should_StillRecord", caseIndex: null).Outcome.ShouldBe("passed");
      One(records, "Should_RecordTheLaterClass", caseIndex: null).Outcome.ShouldBe("passed");
      records.ShouldNotContain(durationRow => durationRow.ClassName.Contains("Nested", StringComparison.Ordinal));
    }

    [KnownTautology("child process asserts the durations file")]
    public static async Task SingleFile_Should_WriteTheDefaultPathForThatClassOnly()
    {
      using DurationsWorkspace durationsWorkspace = new();
      string directory = durationsWorkspace.Root;
      CommandOutput commandOutput = await LaunchAsync("single", durationsPath: null, optOut: false, directory);
      commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);
      string[] files = Directory.GetFiles(Path.Combine(directory, "artifacts", "jaribu"), "durations-*.json");
      files.Length.ShouldBe(1, commandOutput.Combined);
      IReadOnlyList<DurationRow> records = SlowTestReport.Read(File.ReadAllText(files[0]));
      records.Count.ShouldBe(4);
      records.ShouldNotContain(durationRow => durationRow.Method == "Should_AlsoPass");
      One(records, "Should_Skip", caseIndex: null).DurationMilliseconds.ShouldBeNull();
    }

    [KnownTautology("child process asserts the durations file")]
    public static async Task DirectoryOverride_Should_IgnoreTheWorkingDirectory()
    {
      using DurationsWorkspace durationsWorkspace = new();
      string workingDirectory = Path.Combine(durationsWorkspace.Root, "cwd");
      string anchor = Path.Combine(durationsWorkspace.Root, "anchor");
      Directory.CreateDirectory(workingDirectory);
      CommandOutput commandOutput = await LaunchAsync(
        "single",
        anchor + Path.DirectorySeparatorChar,
        optOut: false,
        workingDirectory);
      commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);
      string[] files = Directory.GetFiles(anchor, "durations-*.json");
      files.Length.ShouldBe(1, commandOutput.Combined);
      Directory.Exists(Path.Combine(workingDirectory, "artifacts")).ShouldBeFalse(commandOutput.Combined);
      SlowTestReport.Read(File.ReadAllText(files[0])).Count.ShouldBe(4);
    }

    [KnownTautology("child process asserts the durations file")]
    public static async Task OptOut_Should_WriteNothing()
    {
      using DurationsWorkspace durationsWorkspace = new();
      string path = Path.Combine(durationsWorkspace.Root, "durations.json");
      CommandOutput commandOutput = await LaunchAsync("multi", path, optOut: true, workingDirectory: FindRepoRoot());
      commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);
      File.Exists(path).ShouldBeFalse(commandOutput.Combined);
    }

    private static DurationRow One(IReadOnlyList<DurationRow> records, string method, int? caseIndex)
    {
      return records.Single(durationRow => durationRow.Method == method && durationRow.CaseIndex == caseIndex);
    }

    private static Task<CommandOutput> LaunchAsync(
      string mode,
      string? durationsPath,
      bool optOut,
      string workingDirectory)
    {
      string root = FindRepoRoot();
      string probe = Path.Combine(
        root,
        "tests",
        "timewarp-jaribu",
        "single-file-tests",
        "core",
        "fixtures",
        "durations-probe.cs");
      return DotNet.Builder()
        .WithArguments("run", probe, "--", mode)
        .WithWorkingDirectory(workingDirectory)
        .WithEnvironmentVariable("JARIBU_FILTER_TAG", string.Empty)
        .WithEnvironmentVariable("JARIBU_EXCLUDE_TAG", string.Empty)
        .WithEnvironmentVariable("JARIBU_DURATIONS", optOut ? "0" : string.Empty)
        .WithEnvironmentVariable("JARIBU_DURATIONS_PATH", durationsPath ?? string.Empty)
        .WithNoValidation()
        .WithTimeout(TimeSpan.FromMinutes(3))
        .CaptureAsync();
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

      throw new DirectoryNotFoundException("timewarp-jaribu.slnx was not found.");
    }

    private sealed class DurationsWorkspace : IDisposable
    {
      public string Root { get; } = Directory.CreateTempSubdirectory("jaribu-durations-").FullName;

      public void Dispose() => Directory.Delete(Root, recursive: true);
    }
  }
}
