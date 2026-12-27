#region Purpose
// Launch the MTP validation project with child-local tag selection.
#endregion

#region Design
// Each runner process owns one lazy build, shared even when tests start concurrently.
// Validation cases intentionally fail, so only build failures and deadlines throw here.
#endregion

namespace Mtp_;

internal static class ValidationLauncher
{
  private static readonly string RepoRoot = FindRepoRoot();
  private static readonly TimeSpan ChildDeadline = TimeSpan.FromMinutes(4);
  private static readonly Lazy<Task<string>> ValidationProjectLazy = new(BuildValidationAsync);

  internal static Task<TimeWarp.Amuru.CommandOutput> RunValidationAsync(params string[] arguments) =>
    RunValidationAsync(arguments, filterTag: "");

  internal static async Task<TimeWarp.Amuru.CommandOutput> RunValidationAsync(
    string[] arguments,
    string filterTag,
    string excludeTag = "",
    string sessionLog = "")
  {
    string project = await ValidationProjectLazy.Value;
    TimeWarp.Amuru.CommandOutput commandOutput = await TimeWarp.Amuru.DotNet.Test()
      .WithProject(project)
      .WithNoLogo()
      .WithArguments(["--no-build", "--no-ansi", .. arguments])
      .WithWorkingDirectory(RepoRoot)
      .WithEnvironmentVariable("JARIBU_FILTER_TAG", filterTag)
      .WithEnvironmentVariable("JARIBU_EXCLUDE_TAG", excludeTag)
      .WithEnvironmentVariable("JARIBU_VALIDATION_SESSION_LOG", sessionLog)
      .WithNoValidation()
      .WithTimeout(ChildDeadline)
      .CaptureAsync();

    ThrowIfTimedOut(commandOutput, $"test {string.Join(' ', arguments)}");
    return commandOutput;
  }

  private static async Task<string> BuildValidationAsync()
  {
    string project = Path.Combine(
      RepoRoot,
      "tests",
      "timewarp-jaribu-mtp-validation",
      "timewarp-jaribu-mtp-validation.csproj");
    TimeWarp.Amuru.CommandOutput commandOutput = await TimeWarp.Amuru.DotNet.Build()
      .WithProject(project)
      .WithNoLogo()
      .WithWorkingDirectory(RepoRoot)
      .WithEnvironmentVariable("JARIBU_FILTER_TAG", "")
      .WithEnvironmentVariable("JARIBU_EXCLUDE_TAG", "")
      .WithNoValidation()
      .WithTimeout(ChildDeadline)
      .CaptureAsync();

    ThrowIfTimedOut(commandOutput, $"build {project}");
    if (commandOutput.ExitCode != 0)
    {
      throw new InvalidOperationException($"Validation build failed:{Environment.NewLine}{commandOutput.Combined}");
    }

    return project;
  }

  private static void ThrowIfTimedOut(TimeWarp.Amuru.CommandOutput commandOutput, string command)
  {
    if (commandOutput.ExitCode == TimeWarp.Amuru.CommandResult.TimeoutExitCode)
    {
      throw new TimeoutException($"dotnet {command} exceeded {ChildDeadline}{Environment.NewLine}{commandOutput.Combined}");
    }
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

    throw new InvalidOperationException($"Repository root not found from '{Directory.GetCurrentDirectory()}'.");
  }
}
