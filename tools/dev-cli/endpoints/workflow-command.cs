#region Purpose
// Orchestrates the full CI/CD pipeline
#endregion

#region Design
// PR/merge: classify -> clean -> build -> test [-> pack]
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
// The root is RepoRoot.Find when that directory contains timewarp-jaribu.slnx.
// Otherwise the binary-relative walk, then the working directory.
// The release tag must be "v" plus the version `dotnet msbuild -getProperty:Version`
// evaluates for each packable project. A props string search is not used.
// A NuGet flat-container index is known only on HTTP 200. Any other status, and a
// failed request, is unknown and the release stops. On 200, the shared check-version
// handler decides whether that evaluated version is already published.
// Pack deletes artifacts/packages first and rebuilds each packable project with
// JaribuExposeInternals=false so the testing platform omits its test
// InternalsVisibleTo grants. Pack and release both require artifacts/packages to
// hold exactly one nupkg per packable id at the evaluated version, and refuse any
// packed lib assembly that still grants internals. Push sends that list, not a
// glob, with --skip-duplicate.
// Auto-detects mode from GITHUB_EVENT_NAME. A non-empty API key also selects release.
// The key is NUGET_API_KEY or --api-key. Push forwards it only as NUGET_API_KEY.
// NuGet 7.6 and later read that variable, so the key is not a child-process argument.
// OIDC Trusted Publishing supplies the key on the release job; GH_TOKEN there
// lets gh list runs and download the artifact.

// Auto-detect from GitHub Actions environment
// Step 1: Clean
// Step 2: Build
// Step 3: Test (ci-runner and the CI-safe MTP project)
// Step 4: Pack the release packages (uploaded as Packages-<run_number> on master)
// Step 1: Tag gate
// Step 2: NuGet index and the shared check-version gate
// Step 3: Successful CI runs of workflow.yml at the tagged commit
// Step 4: Download the newest live Packages-* artifact among them
// Step 5: The downloaded set is exactly the packable set at this version, with no grants
// Step 6: Push the promoted bytes
// GeneratePackageOnBuild is on, so a forced rebuild writes the package. An
// incremental pack after the Release test build skips CoreCompile and keeps
// the InternalsVisibleTo grants it compiled in; a clean followed by pack hits
// NU5026 for the same reason. Rebuild with the grants off instead.
#endregion

namespace DevCli.Commands;

[NuruRoute("workflow", Description = "Run full CI/CD pipeline")]
internal sealed class WorkflowCommand : ICommand<Unit>
{
  private const string NuGetApiKeyVariable = "NUGET_API_KEY";

  [Option("api-key", Description = "NuGet API key for publishing. NUGET_API_KEY is preferred so the key is not a process argument.")]
  public string? ApiKey { get; set; }

  [Option("pack", Description = "PR/merge mode: pack the release packages into artifacts/packages after test.")]
  public bool Pack { get; set; }

  internal sealed class Handler : IRequestHandler<WorkflowCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private readonly IRepoCleanService RepoCleanService;
    private readonly NuGetVersionService NuGetVersionService;
    private readonly IRepoConfigService RepoConfigService;
    private readonly IPackableProjectService PackableProjectService;

    public Handler(
      ITerminal terminal,
      IRepoCleanService repoCleanService,
      NuGetVersionService nuGetVersionService,
      IRepoConfigService repoConfigService,
      IPackableProjectService packableProjectService)
    {
      Terminal = terminal;
      RepoCleanService = repoCleanService;
      NuGetVersionService = nuGetVersionService;
      RepoConfigService = repoConfigService;
      PackableProjectService = packableProjectService;
    }

    public async ValueTask<Unit> Handle(WorkflowCommand command, CancellationToken ct)
    {
      string? eventName = Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME");
      string? apiKey = ResolveApiKey(command.ApiKey);
      bool isRelease = eventName == "release" || !string.IsNullOrWhiteSpace(apiKey);

      string? repoRoot = RepoRoot.Find();
      if (repoRoot is null || !File.Exists(Path.Combine(repoRoot, "timewarp-jaribu.slnx")))
      {
        string fromBinary = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        repoRoot = File.Exists(Path.Combine(fromBinary, "timewarp-jaribu.slnx"))
          ? fromBinary
          : Path.GetFullPath(Directory.GetCurrentDirectory());
      }

      if (isRelease)
      {
        await RunReleaseWorkflowAsync(repoRoot, apiKey, ct);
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

      int steps = pack ? 4 : 3;
      Terminal.WriteLine(pack ? "CI Pipeline: clean -> build -> test -> pack" : "CI Pipeline: clean -> build -> test");
      Terminal.WriteLine("");

      Terminal.WriteLine($"Step 1/{steps}: Clean");
      int exitCode = await DotNet.Clean(Path.Combine(repoRoot, "timewarp-jaribu.slnx"))
        .WithVerbosity("q")
        .WithWorkingDirectory(repoRoot)
        .RunAsync(cancellationToken);
      if (exitCode != 0) throw new InvalidOperationException("Clean failed!");

      Terminal.WriteLine($"\nStep 2/{steps}: Build");
      exitCode = await DotNet.Build(Path.Combine(repoRoot, "timewarp-jaribu.slnx"))
        .WithConfiguration("Release")
        .WithWorkingDirectory(repoRoot)
        .RunAsync(cancellationToken);
      if (exitCode != 0) throw new InvalidOperationException("Build failed!");

      Terminal.WriteLine($"\nStep 3/{steps}: Test");
      await CiTestSuite.RunAsync(repoRoot, cancellationToken).ConfigureAwait(false);

      if (pack)
      {
        Terminal.WriteLine($"\nStep 4/{steps}: Pack");
        await PackAsync(repoRoot, cancellationToken).ConfigureAwait(false);
      }

      Terminal.WriteLine("\n✓ CI Pipeline completed successfully");
    }

    private async Task RunReleaseWorkflowAsync(string repoRoot, string? apiKey, CancellationToken cancellationToken)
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
      if (!ReleaseGate.TagMatchesVersion(releaseTag, version))
      {
        string shownTag = string.IsNullOrWhiteSpace(releaseTag) ? "(not set)" : releaseTag;
        throw new InvalidOperationException(
          $"Release tag '{shownTag}' does not match {ReleaseGate.ExpectedTag(version)}.");
      }

      Terminal.WriteLine($"Current version: {version}");
      Terminal.WriteLine($"Release tag: {ReleaseGate.ExpectedTag(version)}");

      Terminal.WriteLine("\nStep 2/6: Check Version");
      await EnsureNuGetIndexKnownAsync(packableProjects, cancellationToken).ConfigureAwait(false);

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
      if (string.IsNullOrEmpty(apiKey))
      {
        throw new InvalidOperationException("Release push needs a NuGet API key (NUGET_API_KEY or --api-key).");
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
          .WithProperty("PackageOutputPath", artifactsDir + Path.DirectorySeparatorChar)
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

    private static string? ResolveApiKey(string? optionApiKey)
    {
      if (!string.IsNullOrWhiteSpace(optionApiKey))
      {
        return optionApiKey;
      }

      string? environmentApiKey = Environment.GetEnvironmentVariable(NuGetApiKeyVariable);
      if (string.IsNullOrWhiteSpace(environmentApiKey))
      {
        return null;
      }

      return environmentApiKey;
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

    private async Task EnsureNuGetIndexKnownAsync
    (
      IReadOnlyList<PackableProject> packableProjects,
      CancellationToken cancellationToken
    )
    {
      Terminal.WriteLine("Checking NuGet.org...");
      using HttpClient httpClient = new();
      foreach (PackableProject packableProject in packableProjects)
      {
        Uri uri = NuGetVersionService.GetIndexUrl(packableProject.PackageId);
        HttpResponseMessage httpResponseMessage;
        try
        {
          httpResponseMessage = await httpClient.GetAsync(uri, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException httpRequestException)
        {
          throw new InvalidOperationException(
            $"NuGet.org index for {packableProject.PackageId} could not be read ({httpRequestException.Message}). Availability is unknown.",
            httpRequestException);
        }

        using (httpResponseMessage)
        {
          int statusCode = (int)httpResponseMessage.StatusCode;
          if (!ReleaseGate.IndexStatusIsKnown(statusCode))
          {
            throw new InvalidOperationException(
              $"NuGet.org index for {packableProject.PackageId} returned HTTP {statusCode}. Availability is unknown.");
          }
        }

        Terminal.WriteLine($"  {packableProject.PackageId}: index HTTP 200");
      }
    }

  }
}
