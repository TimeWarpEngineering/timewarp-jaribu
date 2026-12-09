#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Proves multi-tag include and exclude through dotnet test.
#endregion

#region Design
// Each selection is a separate dotnet test of the validation assembly.
// A blank JARIBU_FILTER_TAG and JARIBU_EXCLUDE_TAG are set unless the call
// sets that variable, so a developer shell cannot change the table.
// The skipped-node message is the text dotnet test prints.
// Each child has a four-minute deadline. The method timeout covers four children.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace Mtp_
{
  using System.Text.RegularExpressions;
  using TimeWarp.Amuru;

  [TestTag("Jaribu")]
  public partial class TagFilter_Given_
  {
    private const int FourChildTimeoutMilliseconds = 1_200_000;

    private static readonly TimeSpan ChildDeadline = TimeSpan.FromMinutes(4);

    [ModuleInitializer]
    internal static void Register() => RegisterTests<TagFilter_Given_>();

    [Timeout(FourChildTimeoutMilliseconds)]
    public static async Task FilterTags_Should_IncludeAnyThenExclude()
    {
      CommandOutput includeAnyCommandOutput = await RunValidationAsync(
        ["--", "--filter-tag", "MtpValidation", "--filter-tag", "EdgeCases"]);
      string includeText = Normalize(includeAnyCommandOutput.Combined);
      includeText.ShouldContain("failed FailingWithExceptionTest");
      includeText.ShouldContain("failed NullReferenceExceptionTest");
      includeText.ShouldContain("skipped SetupWasCalledTest");
      includeText.ShouldContain("No matching tag 'MtpValidation', 'EdgeCases'");

      CommandOutput excludedCommandOutput = await RunValidationAsync(
        ["--", "--exclude-tag", "EdgeCases", "--filter-class", "EdgeCase"]);
      string excludedText = Normalize(excludedCommandOutput.Combined);
      excludedText.ShouldContain("skipped NullReferenceExceptionTest");
      excludedText.ShouldContain("excluded by tag \"EdgeCases\"");
      excludedText.ShouldNotContain("failed NullReferenceExceptionTest");
      SummaryCount(excludedText, "succeeded").ShouldBe(0);

      CommandOutput bothCommandOutput = await RunValidationAsync(
        ["--", "--filter-tag", "MtpValidation", "--exclude-tag", "MtpValidation", "--filter-class", "Basic"]);
      string bothText = Normalize(bothCommandOutput.Combined);
      bothText.ShouldContain("skipped PassingTest");
      bothText.ShouldContain("skipped FailingWithExceptionTest");
      bothText.ShouldContain("excluded by tag \"MtpValidation\"");
      bothText.ShouldNotContain("failed FailingWithExceptionTest");

      CommandOutput environmentCommandOutput = await RunValidationAsync(
        ["--", "--filter-class", "Tests"],
        ("JARIBU_FILTER_TAG", "MtpValidation,EdgeCases"),
        ("JARIBU_EXCLUDE_TAG", "EdgeCases"));
      string environmentText = Normalize(environmentCommandOutput.Combined);
      environmentText.ShouldContain("failed FailingWithExceptionTest");
      environmentText.ShouldContain("skipped NullReferenceExceptionTest");
      environmentText.ShouldContain("excluded by tag \"EdgeCases\"");
      environmentText.ShouldContain("skipped SetupWasCalledTest");
      environmentText.ShouldContain("No matching tag 'MtpValidation', 'EdgeCases'");
      await Task.CompletedTask;
    }

    private static string Normalize(string output)
    {
      string withoutCarriageReturns = output.Replace("\r", "", StringComparison.Ordinal);
      return AnsiEscape().Replace(withoutCarriageReturns, "");
    }

    [GeneratedRegex(@"\x1b\[[0-9;]*m", RegexOptions.CultureInvariant)]
    private static partial Regex AnsiEscape();

    private static int SummaryCount(string output, string label)
    {
      Match match = Regex.Match(output, $@"^\s*{label}: (\d+)\s*$", RegexOptions.Multiline);
      match.Success.ShouldBeTrue(output);
      return int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
    }

    private static Task<CommandOutput> RunValidationAsync(params string[] arguments)
    {
      return RunValidationAsync(arguments, environment: []);
    }

    private static async Task<CommandOutput> RunValidationAsync(
      string[] arguments,
      params (string Name, string Value)[] environment)
    {
      string root = FindRepoRoot();
      string project = Path.Combine(
        root,
        "tests",
        "timewarp-jaribu-mtp-validation",
        "timewarp-jaribu-mtp-validation.csproj");

      DotNetTestBuilder dotNetTestBuilder = DotNet.Test()
        .WithProject(project)
        .WithNoLogo()
        .WithArguments(arguments)
        .WithWorkingDirectory(root)
        .WithNoValidation()
        .WithTimeout(ChildDeadline);

      bool sawFilter = false;
      bool sawExclude = false;
      foreach ((string name, string value) in environment)
      {
        if (name == "JARIBU_FILTER_TAG")
        {
          sawFilter = true;
        }

        if (name == "JARIBU_EXCLUDE_TAG")
        {
          sawExclude = true;
        }

        dotNetTestBuilder = dotNetTestBuilder.WithEnvironmentVariable(name, value);
      }

      if (!sawFilter)
      {
        dotNetTestBuilder = dotNetTestBuilder.WithEnvironmentVariable("JARIBU_FILTER_TAG", "");
      }

      if (!sawExclude)
      {
        dotNetTestBuilder = dotNetTestBuilder.WithEnvironmentVariable("JARIBU_EXCLUDE_TAG", "");
      }

      CommandOutput commandOutput = await dotNetTestBuilder.CaptureAsync();
      if (commandOutput.ExitCode == CommandResult.TimeoutExitCode)
      {
        throw new TimeoutException
        (
          $"dotnet test exceeded {ChildDeadline}: {string.Join(' ', arguments)}{Environment.NewLine}{Normalize(commandOutput.Combined)}"
        );
      }

      return commandOutput;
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
  }
}
