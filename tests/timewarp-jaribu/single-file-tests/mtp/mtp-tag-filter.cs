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
        filterTag: "MtpValidation,EdgeCases",
        excludeTag: "EdgeCases");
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
  }
}
