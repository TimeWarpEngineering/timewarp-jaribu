#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Out-of-process check that the validation project reports the expected node states.
#endregion

#region Design
// Each filter is a separate dotnet test of tests/timewarp-jaribu-mtp-validation.
// The child is captured silently. Assertions still receive that text, and a
// passing parent log does not repeat the validation project's intentional failures.
// --output Detailed names every node. A timed-out node is the host line
// "failed (canceled)", and the summary counts it as failed.
// --list-tests prints discovered display names and does not run them.
// A blank JARIBU_FILTER_TAG is set on the child so a developer shell cannot change the table.
// SDK 10 publishes a dropped signature warning as an extra skipped node. That node is ignored.
// Each child has a four-minute deadline and is killed when it expires.
// Each method has a longer [Timeout] so the runner stops waiting if that capture does not return.

// --output Detailed is the MTP console option, not dotnet test's --output path,
// so it goes through WithArguments and not WithOutput.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace Mtp_
{
  using System.Text.RegularExpressions;
  using TimeWarp.Amuru;

  [TestTag("Jaribu")]
  public partial class ValidationHarness_Given_
  {
    private const string PassingPath =
      "/timewarp-jaribu-mtp-validation/TimeWarp.Jaribu.MtpValidation/BasicTests/PassingTest";

    private const int OneChildTimeoutMilliseconds = 300_000;

    private const int TwoChildTimeoutMilliseconds = 600_000;

    private static readonly TimeSpan ChildDeadline = TimeSpan.FromMinutes(4);

    private static readonly ExpectedNode[] BasicNodes =
    [
      new("passed", "PassingTest"),
      new("passed", "AssertionPassingTest"),
      new("passed", "AsyncWithDelayTest"),
      new("failed", "FailingWithExceptionTest"),
      new("failed", "FailingWithAssertionTest"),
      new("skipped", "SkippedTest"),
      new("skipped", "SkippedFeatureTest"),
      new("failed (canceled)", "TimeoutExceededTest"),
      new("passed", "TimeoutNotExceededTest")
    ];

    private static readonly ExpectedNode[] EdgeCasesTagNodes =
    [
      new("failed", "NullReferenceExceptionTest"),
      new("failed", "ArgumentExceptionTest"),
      new("passed", "WorkThenPassTest"),
      new("passed", "MultipleAssertionsPassTest"),
      new("passed", "QuickOperationWithTimeoutTest"),
      new("skipped", "FailThenPass"),
      new("skipped", "PassingTest"),
      new("skipped", "AssertionPassingTest"),
      new("skipped", "AsyncWithDelayTest"),
      new("skipped", "FailingWithExceptionTest"),
      new("skipped", "FailingWithAssertionTest"),
      new("skipped", "SkippedTest"),
      new("skipped", "SkippedFeatureTest"),
      new("skipped", "TimeoutExceededTest"),
      new("skipped", "TimeoutNotExceededTest"),
      new("skipped", "SetupWasCalledTest"),
      new("skipped", "SetupCalledMultipleTimesTest"),
      new("skipped", "Real")
    ];

    [ModuleInitializer]
    internal static void Register() => RegisterTests<ValidationHarness_Given_>();

    [Timeout(OneChildTimeoutMilliseconds)]
    [KnownTautology("child-process test")]
    public static async Task FilterTag_Should_MatchTheExpectedTable()
    {
      CommandOutput commandOutput = await RunValidationAsync(detailed: true, "--", "--filter-tag", "EdgeCases");
      AssertExit(commandOutput, 2);
      AssertSameNodes(ParseRun(commandOutput.Combined), EdgeCasesTagNodes, commandOutput.Combined);
    }

    [Timeout(OneChildTimeoutMilliseconds)]
    [KnownTautology("child-process test")]
    public static async Task FilterClass_Should_MatchTheExpectedTable()
    {
      CommandOutput commandOutput = await RunValidationAsync(detailed: true, "--", "--filter-class", "Basic");
      AssertExit(commandOutput, 2);
      AssertSameNodes(ParseRun(commandOutput.Combined), BasicNodes, commandOutput.Combined);
    }

    [Timeout(OneChildTimeoutMilliseconds)]
    [KnownTautology("child-process test")]
    public static async Task FilterMethod_Should_MatchTheExpectedTable()
    {
      ExpectedNode[] expected =
      [
        new("passed", "PassingTest"),
        new("passed", "AssertionPassingTest")
      ];
      CommandOutput commandOutput = await RunValidationAsync(detailed: true, "--", "--filter-method", "PassingTest");
      AssertExit(commandOutput, 0);
      AssertSameNodes(ParseRun(commandOutput.Combined), expected, commandOutput.Combined);
    }

    [Timeout(OneChildTimeoutMilliseconds)]
    [KnownTautology("child-process test")]
    public static async Task TreeNodeFilter_Should_MatchTheExpectedTable()
    {
      ExpectedNode[] expected = [new("passed", "PassingTest")];
      CommandOutput commandOutput = await RunValidationAsync(detailed: true, "--", "--treenode-filter", PassingPath);
      AssertExit(commandOutput, 0);
      AssertSameNodes(ParseRun(commandOutput.Combined), expected, commandOutput.Combined);
    }

    [Timeout(TwoChildTimeoutMilliseconds)]
    [KnownTautology("child-process test")]
    public static async Task ListTests_Should_MatchTheExpectedTable()
    {
      CommandOutput basicCommandOutput = await RunValidationAsync(detailed: false, "--list-tests", "--", "--filter-class", "Basic");
      AssertExit(basicCommandOutput, 0);
      string[] expectedNames = [.. BasicNodes.Select(expectedNode => expectedNode.Name)];
      ListedNames(basicCommandOutput.Combined).ShouldBe(expectedNames, basicCommandOutput.Combined);
      DiscoveredCount(basicCommandOutput.Combined).ShouldBe(BasicNodes.Length);

      CommandOutput taggedCommandOutput = await RunValidationAsync(
        detailed: false,
        "--list-tests",
        "--",
        "--filter-class",
        "InputIdentity",
        "--filter-tag",
        "EdgeCases");
      AssertExit(taggedCommandOutput, 0);
      ListedNames(taggedCommandOutput.Combined).ShouldBe(["FailThenPass"], taggedCommandOutput.Combined);
      DiscoveredCount(taggedCommandOutput.Combined).ShouldBe(1);
    }

    [Timeout(OneChildTimeoutMilliseconds)]
    [KnownTautology("child-process test")]
    public static async Task Session_Should_ShareOneFixtureAcrossClassesUntilClose()
    {
      string logPath = Path.GetTempFileName();
      try
      {
        CommandOutput commandOutput = await RunValidationWithLogAsync(
          logPath, true, "--", "--filter-class", "SessionTests");
        AssertExit(commandOutput, 0);
        string[] events = await File.ReadAllLinesAsync(logPath);
        events.Length.ShouldBe(4);
        events[0].ShouldBe("create");
        events[1..3].Order(StringComparer.Ordinal).ShouldBe(["FirstUse", "SecondUse"]);
        events[3].ShouldBe("dispose");
      }
      finally
      {
        File.Delete(logPath);
      }
    }

    private static void AssertExit(CommandOutput commandOutput, int exitCode)
    {
      commandOutput.ExitCode.ShouldBe(exitCode, Normalize(commandOutput.Combined));
    }

    private static void AssertSameNodes(
      IReadOnlyList<ReportedNode> actual,
      IReadOnlyList<ExpectedNode> expected,
      string output)
    {
      List<string> actualText =
      [
        .. actual
          .Where(reportedNode => !IsHostSignatureWarning(reportedNode))
          .Select(reportedNode => $"{reportedNode.State} {reportedNode.Name}")
          .Order(StringComparer.Ordinal)
      ];
      List<string> expectedText =
      [
        .. expected
          .Select(expectedNode => $"{expectedNode.State} {expectedNode.Name}")
          .Order(StringComparer.Ordinal)
      ];
      actualText.ShouldBe(expectedText, Normalize(output));
    }

    private static bool IsHostSignatureWarning(ReportedNode reportedNode)
    {
      return reportedNode.Name.Contains("Near-miss", StringComparison.Ordinal) ||
        reportedNode.Name.Contains("ReturnsTaskOfInt", StringComparison.Ordinal);
    }

    private static List<ReportedNode> ParseRun(string output)
    {
      List<ReportedNode> nodes = [];
      foreach (string line in Normalize(output).Split('\n'))
      {
        Match match = RunNode().Match(line);
        if (!match.Success)
        {
          continue;
        }

        nodes.Add(new ReportedNode(match.Groups[1].Value, match.Groups[2].Value));
      }

      return nodes;
    }

    private static string[] ListedNames(string output)
    {
      List<string> names = [];
      foreach (string line in Normalize(output).Split('\n'))
      {
        Match match = ListedName().Match(line);
        if (match.Success)
        {
          names.Add(match.Groups[1].Value);
        }
      }

      return [.. names];
    }

    private static int DiscoveredCount(string output)
    {
      Match match = DiscoveredLine().Match(Normalize(output));
      match.Success.ShouldBeTrue(Normalize(output));
      return int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
    }

    private static string Normalize(string output)
    {
      string withoutCarriageReturns = output.Replace("\r", "", StringComparison.Ordinal);
      return AnsiEscape().Replace(withoutCarriageReturns, "");
    }

    private static Task<CommandOutput> RunValidationAsync(bool detailed, params string[] arguments)
      => RunValidationWithLogAsync(string.Empty, detailed, arguments);

    private static async Task<CommandOutput> RunValidationWithLogAsync(string logPath, bool detailed, params string[] arguments)
    {
      string root = FindRepoRoot();
      string project = Path.Combine(
        root,
        "tests",
        "timewarp-jaribu-mtp-validation",
        "timewarp-jaribu-mtp-validation.csproj");
      List<string> extensionArguments = ["--no-ansi"];
      if (detailed)
      {
        extensionArguments.Add("--output");
        extensionArguments.Add("Detailed");
      }

      extensionArguments.AddRange(arguments);
      CommandOutput commandOutput = await DotNet.Test()
        .WithProject(project)
        .WithNoLogo()
        .WithArguments([.. extensionArguments])
        .WithWorkingDirectory(root)
        .WithEnvironmentVariable("JARIBU_FILTER_TAG", "")
        .WithEnvironmentVariable("JARIBU_VALIDATION_SESSION_LOG", logPath)
        .WithNoValidation()
        .WithTimeout(ChildDeadline)
        .CaptureAsync();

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

    [GeneratedRegex(
      @"^(passed|failed \(canceled\)|failed|skipped|timeout|error|cancelled) ([A-Za-z_][A-Za-z0-9_]*(?:\([^)]*\))?)(?: \(\d+ms\))?$",
      RegexOptions.CultureInvariant)]
    private static partial Regex RunNode();

    [GeneratedRegex(@"^  ([A-Za-z_][A-Za-z0-9_]*(?:\([^)]*\))?)$", RegexOptions.CultureInvariant)]
    private static partial Regex ListedName();

    [GeneratedRegex(@"^Discovered (\d+) tests\.$", RegexOptions.CultureInvariant | RegexOptions.Multiline)]
    private static partial Regex DiscoveredLine();

    [GeneratedRegex(@"\x1b\[[0-9;]*m", RegexOptions.CultureInvariant)]
    private static partial Regex AnsiEscape();

    private readonly record struct ExpectedNode(string State, string Name);

    private readonly record struct ReportedNode(string State, string Name);
  }
}
