#region Purpose
// Orchestrates the full CI/CD pipeline
#endregion

#region Design
// PR/merge: classify -> build -> test [-> pack]
// Classify is PullRequestBuildClassifier (TimeWarp.Nuru.DevCli). On a pull
// request that changes only declared non-build paths it prints its message
// and the run exits 0. Push and release do not take that skip. readme.md and
// assets/logo.png are packed, so .tools/timewarp/dev-cli/dev.jsonc lists them under
// pullRequestBuild.buildPaths. There is no local copy of the rule.
// --pack adds the pack step. workflow.yml passes it on the ubuntu leg only; that
// leg uploads artifacts/packages as Packages-<run_number> on master (task 074).
// Release: tag-gate -> check-version -> locate-run -> download-artifact -> verify -> push
// Release is the package promotion model (DevCli CiRunPromotion): it builds,
// tests, and packs nothing. It ships the bytes a successful workflow.yml run at
// the tagged commit uploaded. Locate-run excludes pull_request runs and puts push
// runs first; the first candidate with a live Packages-* artifact is downloaded
// into a cleared artifacts/packages.
// Test runs ci-runner and the CI-safe MTP project on the PR/merge pipeline.
// Both inherit JARIBU_FILTER_TAG. The workflow sets it per OS leg.
// The release tag must be "v" plus the version `dotnet msbuild -getProperty:Version`
// evaluates for each packable project. A props string search is not used.
// The shared check-version gate handles NuGet availability and published versions.
// Pack deletes artifacts/packages first and rebuilds each packable project with
// JaribuExposeInternals=false so the testing platform omits its test
// InternalsVisibleTo grants. Pack and release both require artifacts/packages to
// hold exactly one nupkg per packable id at the evaluated version, and refuse any
// packed lib assembly that still grants internals. Push sends that list, not a
// glob, with --skip-duplicate.
// Only a release event selects promotion. Push reads NUGET_API_KEY from the environment.
// NuGet 7.6 and later read that variable, so the key is not a child-process argument.
// OIDC Trusted Publishing supplies the key on the release job; GH_TOKEN there
// lets gh list runs and download the artifact.

// Step 1: Tag gate
// Step 2: The shared check-version gate
// Step 3: Successful CI runs of workflow.yml at the tagged commit
// Step 4: Download the newest live Packages-* artifact among them
// Step 5: The downloaded set is exactly the packable set at this version, with no grants
// Step 6: Push the promoted bytes
// An incremental pack can reuse the Release test assembly with its grants.
// Force a rebuild with grants off and keep that property on pack. PackJaribuAnalyzer
// invokes Build, so --no-build would fail with NETSDK1085.
// GeneratePackageOnBuild used to disable pack's build, causing NU5026 after clean.
#endregion

namespace DevCli.Commands;

[NuruRoute("workflow", Description = "Run full CI/CD pipeline")]
internal sealed class WorkflowCommand : ICommand<Unit>
{
  private const string NuGetApiKeyVariable = "NUGET_API_KEY";

  [Option("pack", Description = "PR/merge mode: pack the release packages into artifacts/packages after test.")]
  public bool Pack { get; set; }

  internal sealed class Handler : IRequestHandler<WorkflowCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private readonly NuGetVersionService NuGetVersionService;
    private readonly IRepoConfigService RepoConfigService;
    private readonly IPackableProjectService PackableProjectService;

    public Handler(
      ITerminal terminal,
      NuGetVersionService nuGetVersionService,
      IRepoConfigService repoConfigService,
      IPackableProjectService packableProjectService)
    {
      Terminal = terminal;
      NuGetVersionService = nuGetVersionService;
      RepoConfigService = repoConfigService;
      PackableProjectService = packableProjectService;
    }

    public async ValueTask<Unit> Handle(WorkflowCommand command, CancellationToken ct)
    {
      string? eventName = Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME");
      if (!RepoRoot.TryFind(Terminal, out string repoRoot)) return Unit.Value;

      if (CiModeDetector.DetermineMode(null, eventName) == CiMode.Release)
      {
        await RunReleaseWorkflowAsync(repoRoot, ct);
      }
      else
      {
        await RunPrWorkflowAsync(repoRoot, command.Pack, ct);
      }

      return Unit.Value;
    }

    private async Task RunPrWorkflowAsync(string repoRoot, bool pack, CancellationToken cancellationToken)
    {
      cancellationToken.ThrowIfCancellationRequested();

      PullRequestBuildDecision pullRequestBuildDecision = await PullRequestBuildClassifier.DecideAsync(repoRoot, cancellationToken)
        .ConfigureAwait(false);
      Terminal.WriteLine(pullRequestBuildDecision.Message);
      if (!pullRequestBuildDecision.RequiresBuild)
      {
        return;
      }

      int steps = pack ? 3 : 2;
      Terminal.WriteLine(pack ? "CI Pipeline: build -> test -> pack" : "CI Pipeline: build -> test");
      Terminal.WriteLine("");

      Terminal.WriteLine($"Step 1/{steps}: Build");
      int exitCode = await DotNet.Build(Path.Combine(repoRoot, "timewarp-jaribu.slnx"))
        .WithConfiguration("Release")
        .WithWorkingDirectory(repoRoot)
        .RunAsync(cancellationToken);
      if (exitCode != 0) throw new InvalidOperationException("Build failed!");

      Terminal.WriteLine($"\nStep 2/{steps}: Test");
      await CiTestSuite.RunAsync(repoRoot, cancellationToken).ConfigureAwait(false);

      if (pack)
      {
        Terminal.WriteLine($"\nStep 3/{steps}: Pack");
        await PackAsync(repoRoot, cancellationToken).ConfigureAwait(false);
      }

      Terminal.WriteLine("\n✓ CI Pipeline completed successfully");
    }

    private async Task RunReleaseWorkflowAsync(string repoRoot, CancellationToken cancellationToken)
    {
      Terminal.WriteLine("Release Pipeline: tag-gate -> check-version -> locate-run -> download-artifact -> verify -> push");
      Terminal.WriteLine("");

      Terminal.WriteLine("Step 1/6: Tag Gate");
      IReadOnlyList<PackableProject> packableProjects = await PackableProjectService
        .GetPackableProjectsAsync(repoRoot, cancellationToken)
        .ConfigureAwait(false);
      ReleaseGate.RequirePackageIds([.. packableProjects.Select(packableProject => packableProject.PackageId)]);

      string version = await EvaluateReleaseVersionAsync(repoRoot, packableProjects, cancellationToken);
      string? releaseTag = Environment.GetEnvironmentVariable("GITHUB_REF_NAME");
      TagAssertionResult tagAssertionResult = TagAssertion.Validate(releaseTag, version);
      if (!tagAssertionResult.IsValid)
      {
        throw new InvalidOperationException(tagAssertionResult.Error);
      }

      Terminal.WriteLine($"Current version: {version}");
      Terminal.WriteLine($"Release tag: {releaseTag}");

      Terminal.WriteLine("\nStep 2/6: Check Version");

      Environment.ExitCode = 0;
      CheckVersionCommand.Handler checkVersionHandler = new(
        Terminal,
        NuGetVersionService,
        RepoConfigService,
        PackableProjectService);
      await checkVersionHandler
        .Handle(new CheckVersionCommand { SourceVersion = version }, cancellationToken)
        .ConfigureAwait(false);
      if (Environment.ExitCode != 0)
      {
        throw new InvalidOperationException($"Version {version} is not available to publish.");
      }

      Terminal.WriteLine("\nStep 3/6: Locate CI Run");
      (string headSha, IReadOnlyList<CiRunSummary> candidateRuns) = await ReleasePromotion.LocateCiRunsAsync(repoRoot, cancellationToken)
        .ConfigureAwait(false);
      Terminal.WriteLine($"Found {candidateRuns.Count} candidate CI run(s) for commit {headSha}.");

      Terminal.WriteLine("\nStep 4/6: Download Artifact");
      string artifactsDir = Path.Combine(repoRoot, "artifacts", "packages");
      await ReleasePromotion
        .DownloadPackagesArtifactAsync(Terminal, repoRoot, artifactsDir, headSha, candidateRuns, cancellationToken)
        .ConfigureAwait(false);

      Terminal.WriteLine("\nStep 5/6: Verify Package Set");
      IReadOnlyList<string> packagePaths = VerifyPackages(artifactsDir, packableProjects, version);
      Terminal.WriteLine("Package set verified.");

      Terminal.WriteLine("\nStep 6/6: Push");
      string? apiKey = Environment.GetEnvironmentVariable(NuGetApiKeyVariable);
      if (string.IsNullOrWhiteSpace(apiKey))
      {
        throw new InvalidOperationException("Release push needs a NuGet API key (NUGET_API_KEY).");
      }

      foreach (string packagePath in packagePaths)
      {
        string packageName = Path.GetFileName(packagePath);
        Terminal.WriteLine($"  Pushing {packageName}...");

        int exitCode = await DotNet.NuGet()
          .WithEnvironmentVariable(NuGetApiKeyVariable, apiKey)
          .Push(packagePath)
          .WithSource("https://api.nuget.org/v3/index.json")
          .WithSkipDuplicate()
          .RunAsync(cancellationToken);

        if (exitCode != 0)
        {
          throw new InvalidOperationException($"NuGet push failed: {packageName}");
        }
      }

      Terminal.WriteLine("\n✓ Release Pipeline completed successfully");
      foreach (string packagePath in packagePaths)
      {
        Terminal.WriteLine($"  {Path.GetFileName(packagePath)}");
      }
    }

    private async Task PackAsync(string repoRoot, CancellationToken cancellationToken)
    {
      IReadOnlyList<PackableProject> packableProjects = await PackableProjectService
        .GetPackableProjectsAsync(repoRoot, cancellationToken)
        .ConfigureAwait(false);
      ReleaseGate.RequirePackageIds([.. packableProjects.Select(packableProject => packableProject.PackageId)]);
      string version = await EvaluateReleaseVersionAsync(repoRoot, packableProjects, cancellationToken);

      string artifactsDir = Path.Combine(repoRoot, "artifacts", "packages");
      ReleaseGate.ClearPackageDirectory(artifactsDir);

      foreach (PackableProject packableProject in packableProjects)
      {
        Terminal.WriteLine($"  Packing {packableProject.PackageId} {version}...");

        int exitCode = await DotNet.Build(packableProject.ProjectPath)
          .WithConfiguration("Release")
          .WithNoIncremental()
          .WithProperty("JaribuExposeInternals", "false")
          .WithWorkingDirectory(repoRoot)
          .RunAsync(cancellationToken);

        if (exitCode != 0)
        {
          throw new InvalidOperationException($"Rebuild {packableProject.PackageId} failed!");
        }

        exitCode = await DotNet.Pack(packableProject.ProjectPath)
          .WithConfiguration("Release")
          .WithProperty("JaribuExposeInternals", "false")
          .WithOutput(artifactsDir)
          .WithWorkingDirectory(repoRoot)
          .RunAsync(cancellationToken);

        if (exitCode != 0)
        {
          throw new InvalidOperationException($"Pack {packableProject.PackageId} failed!");
        }
      }

      foreach (string packagePath in VerifyPackages(artifactsDir, packableProjects, version))
      {
        Terminal.WriteLine($"  {Path.GetFileName(packagePath)}");
      }

      await PackageConsumer.CheckAsync(artifactsDir, version, cancellationToken).ConfigureAwait(false);
    }

    private static IReadOnlyList<string> VerifyPackages
    (
      string artifactsDir,
      IReadOnlyList<PackableProject> packableProjects,
      string version
    )
    {
      IReadOnlyList<string> packagePaths = ReleaseGate.RequireFreshPackagePaths(
        artifactsDir,
        [.. packableProjects.Select(packableProject => packableProject.PackageId)],
        version);
      foreach ((string packagePath, PackableProject packableProject) in packagePaths.Zip(packableProjects))
      {
        string[] required = packableProject.PackageId switch
        {
          "TimeWarp.Jaribu" =>
          [
            "lib/net11.0/timewarp-jaribu.dll",
            "analyzers/dotnet/cs/timewarp-jaribu-analyzers.dll",
            "build/TimeWarp.Jaribu.targets",
            "buildTransitive/TimeWarp.Jaribu.targets",
            "tools/jaribu-instrument/timewarp-jaribu-instrument.dll",
            "tools/jaribu-instrument/timewarp-jaribu-instrument.deps.json",
            "tools/jaribu-instrument/timewarp-jaribu-instrument.runtimeconfig.json",
            "tools/jaribu-instrument/Mono.Cecil.dll"
          ],
          "TimeWarp.Jaribu.TestingPlatform" =>
          [
            "lib/net11.0/timewarp-jaribu-testing-platform.dll",
            "build/timewarp.jaribu.testingplatform.props",
            "buildTransitive/timewarp.jaribu.testingplatform.targets"
          ],
          _ => throw new InvalidOperationException($"Unknown package {packableProject.PackageId}.")
        };
        IReadOnlyList<string> missing = NupkgLayoutCheck.FindMissing(packagePath, [.. required, "logo.png", "readme.md"]);
        if (missing.Count > 0)
        {
          throw new InvalidOperationException($"{packagePath} is missing {string.Join(", ", missing)}.");
        }

        ReleaseGate.RequirePackageGrantsNoInternals(packagePath);
      }

      return packagePaths;
    }

    private static async Task<string> EvaluateReleaseVersionAsync
    (
      string repoRoot,
      IReadOnlyList<PackableProject> packableProjects,
      CancellationToken cancellationToken
    )
    {
      string? version = null;
      foreach (PackableProject packableProject in packableProjects)
      {
        string projectVersion = await EvaluateProjectVersionAsync(repoRoot, packableProject.ProjectPath, cancellationToken)
          .ConfigureAwait(false);
        if (version is null)
        {
          version = projectVersion;
          continue;
        }

        if (!string.Equals(version, projectVersion, StringComparison.Ordinal))
        {
          throw new InvalidOperationException(
            $"{packableProject.PackageId} evaluates to {projectVersion}, which differs from {version}.");
        }
      }

      if (string.IsNullOrWhiteSpace(version))
      {
        throw new InvalidOperationException("Could not evaluate <Version> from the packable projects.");
      }

      return version;
    }

    private static async Task<string> EvaluateProjectVersionAsync
    (
      string repoRoot,
      string projectPath,
      CancellationToken cancellationToken
    )
    {
      CommandOutput commandOutput = await DotNet.MsBuild(projectPath)
        .WithGetProperty("Version")
        .WithNoLogo()
        .WithWorkingDirectory(repoRoot)
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);

      if (commandOutput.ExitCode != 0)
      {
        throw new InvalidOperationException(
          $"Could not evaluate <Version> for {projectPath}: {commandOutput.Stderr}");
      }

      string version = commandOutput.Stdout.Trim();
      if (string.IsNullOrWhiteSpace(version) || version.Contains('\n') || version.Contains(' '))
      {
        throw new InvalidOperationException(
          $"MSBuild did not return a single <Version> for {projectPath}.");
      }

      return version;
    }
  }
}
