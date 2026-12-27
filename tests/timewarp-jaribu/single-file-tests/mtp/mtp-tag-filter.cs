#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:include mtp-validation-launcher.cs

#region Purpose
// Proves multi-tag include and exclude through dotnet test.
#endregion

#region Design
// Each selection is a separate dotnet test of the validation assembly.
// A blank JARIBU_FILTER_TAG and JARIBU_EXCLUDE_TAG are set unless the call
// sets that variable, so a developer shell cannot change the table.
// A selection with no nodes uses the platform zero-test exit code.
// Each child has a four-minute deadline. The method timeout covers four children.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace Mtp_
{
  using System.Text.RegularExpressions;
  using TimeWarp.Amuru;
  using static Mtp_.ValidationLauncher;

  [TestTag("Jaribu")]
  public partial class TagFilter_Given_
  {
    private const int FourChildTimeoutMilliseconds = 1_200_000;

    [ModuleInitializer]
    internal static void Register() => RegisterTests<TagFilter_Given_>();

    [Timeout(FourChildTimeoutMilliseconds)]
    public static async Task FilterTags_Should_IncludeAnyThenExclude()
    {
      CommandOutput includeAnyCommandOutput = await RunValidationAsync(
        ["--", "--filter-tag", "MtpValidation", "--filter-tag", "EdgeCases"]);
      string includeText = Normalize(includeAnyCommandOutput.Combined);
      FilteredLines(includeText).ShouldBe(["Filtered out by tag: 4"], includeText);
      includeText.ShouldContain("failed FailingWithExceptionTest");
      includeText.ShouldContain("failed NullReferenceExceptionTest");
      includeText.ShouldNotContain("SetupWasCalledTest");

      CommandOutput excludedCommandOutput = await RunValidationAsync(
        ["--", "--exclude-tag", "EdgeCases", "--filter-class", "EdgeCase"]);
      string excludedText = Normalize(excludedCommandOutput.Combined);
      FilteredLines(excludedText).ShouldBe(["Filtered out by tag: 5"], excludedText);
      excludedCommandOutput.ExitCode.ShouldBe(8, excludedText);
      excludedText.ShouldNotContain("NullReferenceExceptionTest");

      CommandOutput bothCommandOutput = await RunValidationAsync(
        ["--", "--filter-tag", "MtpValidation", "--exclude-tag", "MtpValidation", "--filter-class", "Basic"]);
      string bothText = Normalize(bothCommandOutput.Combined);
      bothCommandOutput.ExitCode.ShouldBe(8, bothText);
      bothText.ShouldNotContain("PassingTest");
      bothText.ShouldNotContain("FailingWithExceptionTest");

      CommandOutput environmentCommandOutput = await RunValidationAsync(
        ["--", "--filter-class", "Tests"],
        filterTag: "MtpValidation,EdgeCases",
        excludeTag: "EdgeCases");
      string environmentText = Normalize(environmentCommandOutput.Combined);
      environmentText.ShouldContain("failed FailingWithExceptionTest");
      environmentText.ShouldNotContain("NullReferenceExceptionTest");
      environmentText.ShouldNotContain("SetupWasCalledTest");
      await Task.CompletedTask;
    }

    private static string[] FilteredLines(string output) =>
      [.. output.Split('\n', StringSplitOptions.TrimEntries)
        .Where(line => line.StartsWith("Filtered out by tag:", StringComparison.Ordinal))];

    private static string Normalize(string output)
    {
      string withoutCarriageReturns = output.Replace("\r", "", StringComparison.Ordinal);
      return AnsiEscape().Replace(withoutCarriageReturns, "");
    }

    [GeneratedRegex(@"\x1b\[[0-9;]*m", RegexOptions.CultureInvariant)]
    private static partial Regex AnsiEscape();
  }
}
