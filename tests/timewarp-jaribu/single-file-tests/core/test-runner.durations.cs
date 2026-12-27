#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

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
  using System.Text.Json;
  using TimeWarp.Amuru;

  [TestTag("Jaribu")]
  public class Durations_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Durations_Given_>();

    [KnownTautology("child process asserts the durations file")]
    public static async Task MultiFile_Should_RecordEveryCaseAndLeaveSkippedUntimed()
    {
      string path = Path.Combine(Path.GetTempPath(), "jaribu-durations-" + Guid.NewGuid().ToString("N") + ".json");
      CommandOutput commandOutput = await LaunchAsync("multi", path, optOut: false, workingDirectory: FindRepoRoot());
      commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);
      File.Exists(path).ShouldBeTrue(commandOutput.Combined);

      List<RecordedCase> records = Read(path);
      records.Count.ShouldBe(6);
      RecordedCase passedRecordedCase = One(records, "Should_Pass", caseIndex: null);
      passedRecordedCase.Outcome.ShouldBe("passed");
      passedRecordedCase.DurationMilliseconds.ShouldNotBeNull();
      passedRecordedCase.Tags.ShouldBe(["Suite", "Fast"]);

      RecordedCase skippedRecordedCase = One(records, "Should_Skip", caseIndex: null);
      skippedRecordedCase.Outcome.ShouldBe("skipped");
      skippedRecordedCase.DurationMilliseconds.ShouldBeNull();
      skippedRecordedCase.Tags.ShouldBe(["Suite"]);

      RecordedCase runtimeSkippedRecordedCase = One(records, "Should_SkipAtRuntime", caseIndex: null);
      runtimeSkippedRecordedCase.Outcome.ShouldBe("skipped");
      runtimeSkippedRecordedCase.DurationMilliseconds.ShouldBeNull();

      RecordedCase firstRecordedCase = One(records, "Should_Echo", caseIndex: 0);
      firstRecordedCase.Arguments.ShouldBe("\"one\"");
      firstRecordedCase.Outcome.ShouldBe("passed");
      RecordedCase secondRecordedCase = One(records, "Should_Echo", caseIndex: 1);
      secondRecordedCase.Arguments.ShouldBe("\"two\"");
      One(records, "Should_AlsoPass", caseIndex: null).Tags.ShouldBeEmpty();
    }

    [KnownTautology("child process asserts the durations file")]
    public static async Task NestedRun_Should_RecordOnlyTheOuterCases()
    {
      string path = Path.Combine(Path.GetTempPath(), "jaribu-durations-" + Guid.NewGuid().ToString("N") + ".json");
      CommandOutput commandOutput = await LaunchAsync("nested", path, optOut: false, workingDirectory: FindRepoRoot());
      commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);
      List<RecordedCase> records = Read(path);
      records.Count.ShouldBe(3);
      One(records, "Should_RunNested", caseIndex: null).Outcome.ShouldBe("passed");
      One(records, "Should_StillRecord", caseIndex: null).Outcome.ShouldBe("passed");
      One(records, "Should_RecordTheLaterClass", caseIndex: null).Outcome.ShouldBe("passed");
      records.ShouldNotContain(recordedCase => recordedCase.ClassName.Contains("Nested", StringComparison.Ordinal));
    }

    [KnownTautology("child process asserts the durations file")]
    public static async Task SingleFile_Should_WriteTheDefaultPathForThatClassOnly()
    {
      string directory = Path.Combine(Path.GetTempPath(), "jaribu-durations-" + Guid.NewGuid().ToString("N"));
      Directory.CreateDirectory(directory);
      CommandOutput commandOutput = await LaunchAsync("single", durationsPath: null, optOut: false, directory);
      commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);
      string[] files = Directory.GetFiles(Path.Combine(directory, "artifacts", "jaribu"), "durations-*.json");
      files.Length.ShouldBe(1, commandOutput.Combined);
      List<RecordedCase> records = Read(files[0]);
      records.Count.ShouldBe(4);
      records.ShouldNotContain(recordedCase => recordedCase.Method == "Should_AlsoPass");
      One(records, "Should_Skip", caseIndex: null).DurationMilliseconds.ShouldBeNull();
    }

    [KnownTautology("child process asserts the durations file")]
    public static async Task DirectoryOverride_Should_IgnoreTheWorkingDirectory()
    {
      string workingDirectory = Path.Combine(Path.GetTempPath(), "jaribu-durations-cwd-" + Guid.NewGuid().ToString("N"));
      string anchor = Path.Combine(Path.GetTempPath(), "jaribu-durations-anchor-" + Guid.NewGuid().ToString("N"));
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
      Read(files[0]).Count.ShouldBe(4);
    }

    [KnownTautology("child process asserts the durations file")]
    public static async Task OptOut_Should_WriteNothing()
    {
      string path = Path.Combine(Path.GetTempPath(), "jaribu-durations-" + Guid.NewGuid().ToString("N") + ".json");
      CommandOutput commandOutput = await LaunchAsync("multi", path, optOut: true, workingDirectory: FindRepoRoot());
      commandOutput.ExitCode.ShouldBe(0, commandOutput.Combined);
      File.Exists(path).ShouldBeFalse(commandOutput.Combined);
    }

    private static RecordedCase One(List<RecordedCase> records, string method, int? caseIndex)
    {
      return records.Single(recordedCase => recordedCase.Method == method && recordedCase.CaseIndex == caseIndex);
    }

    private static List<RecordedCase> Read(string path)
    {
      using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(path));
      JsonElement records = jsonDocument.RootElement.GetProperty("records");
      List<RecordedCase> rows = [];
      foreach (JsonElement record in records.EnumerateArray())
      {
        int? caseIndex = record.GetProperty("caseIndex").ValueKind == JsonValueKind.Null
          ? null
          : record.GetProperty("caseIndex").GetInt32();
        double? duration = record.GetProperty("durationMilliseconds").ValueKind == JsonValueKind.Null
          ? null
          : record.GetProperty("durationMilliseconds").GetDouble();
        string? arguments = record.GetProperty("arguments").ValueKind == JsonValueKind.Null
          ? null
          : record.GetProperty("arguments").GetString();
        List<string> tags = [];
        foreach (JsonElement tag in record.GetProperty("tags").EnumerateArray())
        {
          tags.Add(tag.GetString() ?? string.Empty);
        }

        rows.Add(new RecordedCase(
          record.GetProperty("class").GetString() ?? string.Empty,
          record.GetProperty("method").GetString() ?? string.Empty,
          caseIndex,
          arguments,
          record.GetProperty("outcome").GetString() ?? string.Empty,
          duration,
          tags));
      }

      return rows;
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

    private sealed record RecordedCase(
      string ClassName,
      string Method,
      int? CaseIndex,
      string? Arguments,
      string Outcome,
      double? DurationMilliseconds,
      List<string> Tags);
  }
}
