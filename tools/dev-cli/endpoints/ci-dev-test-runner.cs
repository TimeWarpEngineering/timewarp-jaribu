#region Purpose
// The `dev test` runner for this repo: the full suite is the CI test set, one file is a
// Jaribu runfile run alone.
#endregion
#region Design
// The shared TestCommand (TimeWarp.Nuru.DevCli content/any/test/) owns the route, the options,
// the file checks and the PASS/FAIL report. This repo supplies the runner through
// DevTestRunners.ConfigureRunner.
// RunSuiteAsync calls CiTestSuite, the same call dev workflow makes in CI: the ci-runner
// runfile, then the CI-safe MTP project with coverage. CiTestSuite throws
// InvalidOperationException on a failed leg; the runner prints that message and returns 1.
// Nuru.DevCli beta.31 calls WithFile. Adapt it to the Amuru beta.19 run target until the shared runner migrates.
// RunFileAsync delegates to the shared JaribuDevTestRunner (`dotnet run --file` from the repo
// root). Its suite runfile is the ci-runner path, but its RunSuiteAsync is never called.
// SupportedDevTestOptions is the Jaribu runner's set, --filter-tag and --exclude-tag. Both suite
// legs and every runfile read JARIBU_FILTER_TAG / JARIBU_EXCLUDE_TAG. The MTP leg alone could
// honour --filter, --filter-class and --filter-method, but the runfile leg and named files cannot,
// so those three are not declared and DevTestSession refuses them by name before anything runs.
#endregion

namespace DevCli;

internal static partial class DevTestRunners
{
  static partial void ConfigureRunner(TestCommand testCommand, ref IDevTestRunner? devTestRunner) =>
    devTestRunner = new CiDevTestRunner();
}

internal sealed class CiDevTestRunner : IDevTestRunner
{
  private const string CiRunnerRunfile = "tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs";

  private readonly JaribuDevTestRunner FileJaribuDevTestRunner = new(CiRunnerRunfile);

  public string Name => "jaribu-ci";

  public DevTestOptions SupportedDevTestOptions => FileJaribuDevTestRunner.SupportedDevTestOptions;

  public async ValueTask<int> RunSuiteAsync(DevTestContext devTestContext, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(devTestContext);

    IReadOnlyDictionary<string, string> selectionVariables =
      JaribuDevTestRunner.SelectionVariables(devTestContext.DevTestSelection);
    try
    {
      await Commands.CiTestSuite
        .RunAsync(devTestContext.RepoRoot, selectionVariables, cancellationToken)
        .ConfigureAwait(false);
    }
    catch (InvalidOperationException invalidOperationException)
    {
      global::TimeWarp.Terminal.Terminal.WriteErrorLine(invalidOperationException.Message);
      return 1;
    }

    return 0;
  }

  public ValueTask<int> RunFileAsync(string filePath, DevTestContext devTestContext, CancellationToken cancellationToken) =>
    FileJaribuDevTestRunner.RunFileAsync(filePath, devTestContext, cancellationToken);
}

internal static class DotNetRunBuilderExtensions
{
  internal static DotNetRunBuilder WithFile(this DotNetRunBuilder dotNetRunBuilder, string path) =>
    dotNetRunBuilder.WithTarget(RunTarget.File(path));
}
