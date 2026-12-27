#region Purpose
// Runs the two test targets shared by dev test and the CI workflow.
#endregion

#region Design
// Both targets run the shared tests. Only ci-runner adds the expensive child-process suites.
// dev test and dev workflow both call RunAsync, so a local pass cannot skip MTP.
// Both targets inherit JARIBU_FILTER_TAG. workflow.yml leaves it blank on
// Ubuntu (no filter) and sets it to windows on Windows. The independent
// macos.yml workflow sets JARIBU_FILTER_TAG=macos daily or on manual dispatch.
// The CI runfile covers the full set and fails an empty selection. With an
// include or exclude tag, only its extra suites may match, so MTP can report
// no tests (exit 8). An unfiltered MTP run must still execute tests.
// The validation project is not a third target. Its intentional failures stay
// inside the out-of-process harness that the CI-safe suite executes.
// The CI runfile opts into RunAllTests coverage and writes
// artifacts/coverage/runfile/coverage.cobertura.xml. Its module filter keeps
// TimeWarp.Jaribu, which the default filter excludes, and still drops tests
// and MSBuild nodes. The project include drops dependency assemblies.
// The MTP dotnet test passes
// coverage flags and writes artifacts/coverage/coverage.cobertura.xml.
// A relative --coverage-output is resolved from --results-directory.
// The runner project references Microsoft.Testing.Extensions.CodeCoverage so
// --coverage is a known option. DotNet.Test sets the project, configuration, and
// results directory, and WithArguments appends the coverage extension tokens after
// them, so the command line is unchanged:
// `test <project> --configuration Release --results-directory artifacts/coverage --coverage ...`.
// Amuru (3.0.0-beta.9+) sets TRACEPARENT on each child from Activity.Current, the
// current command span. The test process parents jaribu.class and jaribu.test
// spans to that span.
// Both legs set JARIBU_DURATIONS_PATH to the repository artifacts/jaribu directory
// with a trailing separator. The writer puts durations-<utc>.json there, including
// when the test host's working directory is not the repo root. dev slow-tests
// reads that same directory.
// The optional environment (dev test's JARIBU_FILTER_TAG / JARIBU_EXCLUDE_TAG from
// --filter-tag / --exclude-tag) is set on both legs. dev workflow passes none, so CI is unchanged.
#endregion

namespace DevCli.Commands;

internal static class CiTestSuite
{
  public static Task RunAsync(string repoRoot, CancellationToken cancellationToken) =>
    RunAsync(repoRoot, new Dictionary<string, string>(StringComparer.Ordinal), cancellationToken);

  public static async Task RunAsync(
    string repoRoot,
    IReadOnlyDictionary<string, string> environment,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(environment);

    string durationsDirectory = DurationsDirectory(repoRoot);
    await RunCiRunnerAsync(repoRoot, durationsDirectory, environment, cancellationToken).ConfigureAwait(false);
    await RunMtpRunnerAsync(repoRoot, durationsDirectory, environment, cancellationToken).ConfigureAwait(false);
  }

  private static string DurationsDirectory(string repoRoot)
  {
    string directory = Path.Combine(repoRoot, "artifacts", "jaribu");
    Directory.CreateDirectory(directory);
    return directory + Path.DirectorySeparatorChar;
  }

  private static async Task RunCiRunnerAsync(
    string repoRoot,
    string durationsDirectory,
    IReadOnlyDictionary<string, string> environment,
    CancellationToken cancellationToken)
  {
    string ciTestRunner = Path.Combine(
      repoRoot,
      "tests",
      "timewarp-jaribu",
      "multi-file-runners",
      "ci-runner",
      "run-ci-tests.cs");
    DotNetRunBuilder dotNetRunBuilder = DotNet.Run()
      .WithTarget(RunTarget.File(ciTestRunner))
      .WithWorkingDirectory(repoRoot)
      .WithEnvironmentVariable("JARIBU_DURATIONS_PATH", durationsDirectory);
    foreach (KeyValuePair<string, string> environmentKeyValuePair in environment)
    {
      dotNetRunBuilder = dotNetRunBuilder.WithEnvironmentVariable(environmentKeyValuePair.Key, environmentKeyValuePair.Value);
    }

    int exitCode = await dotNetRunBuilder.RunAsync(cancellationToken);
    if (exitCode != 0)
    {
      throw new InvalidOperationException("Tests failed!");
    }
  }

  private static async Task RunMtpRunnerAsync(
    string repoRoot,
    string durationsDirectory,
    IReadOnlyDictionary<string, string> environment,
    CancellationToken cancellationToken)
  {
    string mtpProject = Path.Combine(
      repoRoot,
      "tests",
      "timewarp-jaribu",
      "multi-file-runners",
      "mtp-runner",
      "timewarp-jaribu-tests-mtp.csproj");
    bool HasTag(string name) =>
      !string.IsNullOrWhiteSpace(environment.TryGetValue(name, out string? value)
        ? value
        : Environment.GetEnvironmentVariable(name));

    List<string> arguments =
    [
      "--coverage",
      "--coverage-output-format",
      "cobertura",
      "--coverage-output",
      "coverage.cobertura.xml"
    ];
    if (HasTag("JARIBU_FILTER_TAG") || HasTag("JARIBU_EXCLUDE_TAG"))
    {
      arguments.AddRange(["--ignore-exit-code", "8"]);
    }

    DotNetTestBuilder dotNetTestBuilder = DotNet.Test()
      .WithProject(mtpProject)
      .WithConfiguration("Release")
      .WithResultsDirectory("artifacts/coverage")
      .WithArguments([.. arguments])
      .WithWorkingDirectory(repoRoot)
      .WithEnvironmentVariable("JARIBU_DURATIONS_PATH", durationsDirectory);
    foreach (KeyValuePair<string, string> environmentKeyValuePair in environment)
    {
      dotNetTestBuilder = dotNetTestBuilder.WithEnvironmentVariable(environmentKeyValuePair.Key, environmentKeyValuePair.Value);
    }

    int exitCode = await dotNetTestBuilder.RunAsync(cancellationToken);
    if (exitCode != 0)
    {
      throw new InvalidOperationException("MTP tests failed!");
    }
  }
}
