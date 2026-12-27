#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:include test-runner.tag-filter.fixtures.cs

#region Purpose
// Proves multi-tag include, exclude, and the removal count on the runfile path.
#endregion

#region Design
// Fixtures stay unregistered. Explicit arguments cover include-any, exclude-any,
// include then exclude, class tags, a comma that stays one tag, and a nested run
// that does not read the environment. The child probe is the depth-0 environment
// comma list, including a trimmed value. Discovery uids match the run.
// Fixtures live in the included sibling.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  using System.Text.RegularExpressions;
  using TimeWarp.Amuru;

  [TestTag("Jaribu")]
  public class TagFilter_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<TagFilter_Given_>();

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task IncludeAny_Should_RunAMethodThatCarriesOneTag()
    {
      TagFilterIncludeFixture.Reset();
      (TestRunStats testRunStats, TagFilterSink tagFilterSink) = await RunAsync<TagFilterIncludeFixture>(
        new TestRunOptions { IncludeTags = ["ci", "smoke"] });

      testRunStats.PassedCount.ShouldBe(3);
      testRunStats.FilteredCount.ShouldBe(1);
      tagFilterSink.FilterLabel.ShouldBe("ci, smoke");
      TagFilterIncludeFixture.CiRuns.ShouldBe(1);
      TagFilterIncludeFixture.SmokeRuns.ShouldBe(1);
      TagFilterIncludeFixture.PlainRuns.ShouldBe(1);
      TagFilterIncludeFixture.UnitRuns.ShouldBe(0);
      tagFilterSink.Results.ShouldNotContain(testNodeInfo => testNodeInfo.DisplayName == nameof(TagFilterIncludeFixture.Unit));
      Discovered<TagFilterIncludeFixture>(new TestRunOptions { IncludeTags = ["ci", "smoke"] }).ShouldBe(CompletedUids(tagFilterSink));
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task FilterTag_Should_KeepACommaInsideOneTag()
    {
      TagFilterIncludeFixture.Reset();
      (TestRunStats testRunStats, TagFilterSink tagFilterSink) = await RunAsync<TagFilterIncludeFixture>(
        new TestRunOptions { IncludeTags = ["ci,smoke"] });

      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.FilteredCount.ShouldBe(3);
      tagFilterSink.FilterLabel.ShouldBe("ci,smoke");
      TagFilterIncludeFixture.PlainRuns.ShouldBe(1);
      TagFilterIncludeFixture.CiRuns.ShouldBe(0);
      tagFilterSink.Results.Count.ShouldBe(1);
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task ExcludeAny_Should_OmitAMethodThatCarriesOneTag()
    {
      TagFilterExcludeFixture.Reset();
      (TestRunStats testRunStats, TagFilterSink tagFilterSink) = await RunAsync<TagFilterExcludeFixture>(
        new TestRunOptions { ExcludeTags = ["Slow", "flaky"] });

      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.FilteredCount.ShouldBe(2);
      tagFilterSink.FilterLabel.ShouldBeNull();
      TagFilterExcludeFixture.PlainRuns.ShouldBe(1);
      TagFilterExcludeFixture.SlowRuns.ShouldBe(0);
      TagFilterExcludeFixture.FlakyRuns.ShouldBe(0);
      tagFilterSink.Results.ShouldNotContain(testNodeInfo => testNodeInfo.DisplayName == nameof(TagFilterExcludeFixture.Slow));
      tagFilterSink.Results.ShouldNotContain(testNodeInfo => testNodeInfo.DisplayName == nameof(TagFilterExcludeFixture.Flaky));
      Discovered<TagFilterExcludeFixture>(new TestRunOptions { ExcludeTags = ["Slow", "flaky"] }).ShouldBe(CompletedUids(tagFilterSink));
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task IncludeThenExclude_Should_OmitTheMethodThatCarriesBoth()
    {
      TagFilterBothFixture.Reset();
      (TestRunStats testRunStats, TagFilterSink tagFilterSink) = await RunAsync<TagFilterBothFixture>(
        new TestRunOptions { IncludeTags = ["smoke"], ExcludeTags = ["slow"] });

      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.FilteredCount.ShouldBe(2);
      TagFilterBothFixture.SmokeRuns.ShouldBe(1);
      TagFilterBothFixture.SmokeSlowRuns.ShouldBe(0);
      TagFilterBothFixture.SlowRuns.ShouldBe(0);
      tagFilterSink.Results.ShouldNotContain(testNodeInfo => testNodeInfo.DisplayName == nameof(TagFilterBothFixture.SmokeSlow));
      tagFilterSink.Results.ShouldNotContain(testNodeInfo => testNodeInfo.DisplayName == nameof(TagFilterBothFixture.Slow));
      Discovered<TagFilterBothFixture>(new TestRunOptions { IncludeTags = ["smoke"], ExcludeTags = ["slow"] })
        .ShouldBe(CompletedUids(tagFilterSink));
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task ClassExclude_Should_OmitEveryMethodWithoutHooks()
    {
      TagFilterClassExcludeFixture.Reset();
      (TestRunStats testRunStats, TagFilterSink tagFilterSink) = await RunAsync<TagFilterClassExcludeFixture>(
        new TestRunOptions { ExcludeTags = ["slow"] });

      testRunStats.PassedCount.ShouldBe(0);
      testRunStats.FilteredCount.ShouldBe(2);
      TagFilterClassExcludeFixture.BodyRuns.ShouldBe(0);
      TagFilterClassExcludeFixture.SetupOnceRuns.ShouldBe(0);
      tagFilterSink.Results.ShouldBeEmpty();
      Discovered<TagFilterClassExcludeFixture>(new TestRunOptions { ExcludeTags = ["slow"] }).ShouldBe(CompletedUids(tagFilterSink));
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task ClassInclude_Should_RunTheClassWhenAnyTagMatches()
    {
      TagFilterClassIncludeFixture.Reset();
      (TestRunStats testRunStats, TagFilterSink tagFilterSink) = await RunAsync<TagFilterClassIncludeFixture>(
        new TestRunOptions { IncludeTags = ["CI", "nightly"] });

      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.FilteredCount.ShouldBe(1);
      tagFilterSink.FilterLabel.ShouldBe("CI, nightly");
      TagFilterClassIncludeFixture.PlainRuns.ShouldBe(1);
      TagFilterClassIncludeFixture.OtherRuns.ShouldBe(0);
      tagFilterSink.Results.ShouldNotContain(testNodeInfo => testNodeInfo.DisplayName == nameof(TagFilterClassIncludeFixture.Other));
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.DiscoverTestCases))]
    public static async Task NestedRun_Should_IgnoreTagEnvironment()
    {
      string? previousInclude = Environment.GetEnvironmentVariable("JARIBU_FILTER_TAG");
      string? previousExclude = Environment.GetEnvironmentVariable("JARIBU_EXCLUDE_TAG");
      try
      {
        Environment.SetEnvironmentVariable("JARIBU_FILTER_TAG", "missing");
        Environment.SetEnvironmentVariable("JARIBU_EXCLUDE_TAG", "slow");
        TagFilterNestedFixture.Reset();
        (TestRunStats currentTestRunStats, TagFilterSink currentTagFilterSink) = await RunAsync<TagFilterNestedFixture>();
        currentTestRunStats.PassedCount.ShouldBe(2);
        currentTestRunStats.SkippedCount.ShouldBe(0);
        TagFilterNestedFixture.SlowRuns.ShouldBe(1);
        Discovered<TagFilterNestedFixture>().ShouldBe(CompletedUids(currentTagFilterSink));

        TagFilterNestedFixture.Reset();
        (TestRunStats excludedTestRunStats, TagFilterSink excludedSinkTagFilterSink) = await RunAsync<TagFilterNestedFixture>(
          new TestRunOptions { ExcludeTags = ["SLOW"] });
        excludedTestRunStats.PassedCount.ShouldBe(1);
        excludedTestRunStats.FilteredCount.ShouldBe(1);
        excludedSinkTagFilterSink.Results.ShouldNotContain(testNodeInfo => testNodeInfo.DisplayName == nameof(TagFilterNestedFixture.Slow));
      }
      finally
      {
        Environment.SetEnvironmentVariable("JARIBU_FILTER_TAG", previousInclude);
        Environment.SetEnvironmentVariable("JARIBU_EXCLUDE_TAG", previousExclude);
      }

      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunOptions), nameof(TestRunOptions.FromArgs))]
    public static async Task Arguments_Should_SelectClassesAndMethodsAndSetPolicy()
    {
      TestRunOptions testRunOptions = TestRunOptions.FromArgs([
        "--filter-class", "INCLUDEfixture", "--filter-method", "SMO",
        "--strict-signatures", "--allow-empty", "--prove", "--strict-tautology", "--require-claims"
      ]);
      testRunOptions.StrictSignatures.ShouldBeTrue();
      testRunOptions.AllowEmpty.ShouldBeTrue();
      testRunOptions.TautologyOptions.ShouldBe(new TautologyOptions(true, true, true, true));
      TestRunOptions.FromArgs(["--per-test-coverage"]).TautologyOptions!.CollectCoverage.ShouldBeTrue();
      TestRunOptions.FromArgs(["--filter-tag", "ci,smoke"]).IncludeTags!.Single().ShouldBe("ci,smoke");
      testRunOptions = testRunOptions with { TautologyOptions = TautologyOptions.Off };
      Discovered<TagFilterIncludeFixture>(testRunOptions).Count.ShouldBe(1);
      (TestRunStats selectedTestRunStats, _) = await RunAsync<TagFilterIncludeFixture>(testRunOptions);
      selectedTestRunStats.PassedCount.ShouldBe(1);
      testRunOptions = testRunOptions with { ClassNameContains = "OtherClass" };
      Discovered<TagFilterIncludeFixture>(testRunOptions).ShouldBeEmpty();
      (TestRunStats omittedTestRunStats, _) = await RunAsync<TagFilterIncludeFixture>(testRunOptions);
      omittedTestRunStats.TotalTests.ShouldBe(0);
    }

    [Proves(typeof(TestRunOptions), nameof(TestRunOptions.FromArgs))]
    public static async Task Arguments_Should_RejectInvalidArityAndUnknownOptions()
    {
      Should.Throw<ArgumentException>(() => TestRunOptions.FromArgs(["--filter-tag", "--allow-empty"]));
      Should.Throw<ArgumentException>(() => TestRunOptions.FromArgs(["--exclude-tag", " "]));
      Should.Throw<ArgumentException>(() => TestRunOptions.FromArgs(["--filter-method", "A", "--filter-method", "B"]));
      Should.Throw<ArgumentException>(() => TestRunOptions.FromArgs(["--allow-empty", "true"]));
      Should.Throw<ArgumentException>(() => TestRunOptions.FromArgs(["--unknown"]));
      await Task.CompletedTask;
    }

    [KnownTautology("child-process test")]
    public static async Task Arguments_Should_FailWhenNameFiltersSelectNothing()
    {
      string classMiss = await LaunchProbeAsync(1, "", "", "--filter-class", "MissingClass");
      classMiss.ShouldContain("No tests matched --filter-class 'MissingClass'");
      string methodMiss = await LaunchProbeAsync(1, "", "", "--filter-method", "MissingMethod", "--allow-empty");
      methodMiss.ShouldContain("No tests matched --filter-method 'MissingMethod'");
    }

    [KnownTautology("child-process test")]
    public static async Task Arguments_Should_NameTagsWhenTheyRemoveEveryNameMatch()
    {
      string include = await LaunchProbeAsync(1, "", "", "--filter-class", "TagFilterProbe",
        "--filter-method", "Slow", "--filter-tag", "missing");
      include.ShouldContain("Tag filters removed every matching test: --filter-tag 'missing'.");
      include.ShouldNotContain("No tests matched");

      string exclude = await LaunchProbeAsync(1, "", "", "--filter-class", "TagFilterProbe",
        "--filter-method", "Slow", "--exclude-tag", "slow");
      exclude.ShouldContain("Tag filters removed every matching test: --exclude-tag 'slow'.");
      exclude.ShouldNotContain("No tests matched");
    }

    [KnownTautology("child-process test")]
    public static async Task Arguments_Should_RunMatchingClass()
    {
      string output = await LaunchProbeAsync(0, "", "", "--filter-class", "tagfilterprobe");
      ShouldShowOutcome(output, "Keep", "PASSED");
      output.ShouldContain("Passed: 5");
    }

    [KnownTautology("child-process test")]
    public static async Task Arguments_Should_OverrideEnvironmentWithRepeatedAndGroupedTags()
    {
      string output = await LaunchProbeAsync(0, "slow", "ci,smoke",
        "--filter-tag", "other", "ci", "--filter-tag", "smoke",
        "--exclude-tag", "unused", "--exclude-tag", "slow");
      ShouldShowOutcome(output, "Keep", "PASSED");
      ShouldShowOutcome(output, "Smoke", "PASSED");
      output.ShouldContain("Passed: 3");
      output.ShouldContain("Filtered out by tag: 2");
    }

    [KnownTautology("child-process test")]
    public static async Task EnvironmentList_Should_TrimAndApplyIncludeThenExclude()
    {
      string environment = await LaunchProbeAsync(0, "ci,smoke", "");
      ShouldShowOutcome(environment, "Keep", "PASSED");
      ShouldShowOutcome(environment, "Smoke", "PASSED");
      environment.ShouldContain("Passed: 4");
      environment.ShouldContain("Filtered out by tag: 1");

      string trimmed = await LaunchProbeAsync(0, " Keep ", "");
      trimmed.ShouldContain("(filtered by tag: Keep)");
      trimmed.ShouldContain("Passed: 2");
      trimmed.ShouldContain("Filtered out by tag: 3");
      ShouldShowOutcome(trimmed, "Untagged", "PASSED");
      ShouldShowOutcome(trimmed, "Keep", "PASSED");

      string both = await LaunchProbeAsync(0, "smoke,Keep", "slow");
      both.ShouldContain("(filtered by tag: smoke, Keep)");
      both.ShouldContain("Passed: 3");
      both.ShouldContain("Filtered out by tag: 2");
      both.ShouldNotContain("Smoke Slow");

      string excludeOnly = await LaunchProbeAsync(0, "", "SLOW");
      excludeOnly.ShouldNotContain("filtered by tag");
      excludeOnly.ShouldContain("Passed: 3");
      excludeOnly.ShouldContain("Filtered out by tag: 2");
      excludeOnly.ShouldNotContain("Test: Slow");
      excludeOnly.ShouldNotContain("Smoke Slow");
      await Task.CompletedTask;
    }

    private static async Task<(TestRunStats Stats, TagFilterSink Sink)> RunAsync<T>(
      TestRunOptions? testRunOptions = null) where T : class
    {
      TagFilterSink tagFilterSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<T>(tagFilterSink, testRunOptions);
      return (testRunStats, tagFilterSink);
    }

    private static List<string> Discovered<T>(TestRunOptions? testRunOptions = null)
    {
      return [.. TestRunner.DiscoverTestCases(typeof(T), testRunOptions).Select(reportedTestCase => reportedTestCase.Uid)];
    }

    private static List<string> CompletedUids(TagFilterSink tagFilterSink) => [.. tagFilterSink.Results.Select(testNodeInfo => testNodeInfo.Uid)];

    private static void ShouldShowOutcome(string report, string testName, string marker)
    {
      string header = "Test: " + testName;
      int headerAt = report.IndexOf(header, StringComparison.Ordinal);
      headerAt.ShouldBeGreaterThanOrEqualTo(0, report);
      int lineEnd = report.IndexOf('\n', headerAt + header.Length);
      lineEnd.ShouldBeGreaterThanOrEqualTo(0, report);
      int nextEnd = report.IndexOf('\n', lineEnd + 1);
      if (nextEnd < 0)
      {
        nextEnd = report.Length;
      }

      string outcome = report[(lineEnd + 1)..nextEnd].TrimEnd('\r');
      outcome.ShouldContain(marker);
    }

    private static async Task<string> LaunchProbeAsync(int expectedExitCode, string filter, string exclude, params string[] arguments)
    {
      string root = FindRepoRoot();
      string probe = Path.Combine(
        root,
        "tests",
        "timewarp-jaribu",
        "single-file-tests",
        "core",
        "fixtures",
        "tag-filter-probe.cs");
      CommandOutput commandOutput = await DotNet.Builder()
        .WithArguments(["run", probe, "--", .. arguments])
        .WithWorkingDirectory(root)
        .WithEnvironmentVariable("JARIBU_FILTER_TAG", filter)
        .WithEnvironmentVariable("JARIBU_EXCLUDE_TAG", exclude)
        .WithNoValidation()
        .WithTimeout(TimeSpan.FromMinutes(3))
        .CaptureAsync();
      string text = Regex.Replace(commandOutput.Combined, @"\x1b\[[0-9;]*m", string.Empty);
      commandOutput.ExitCode.ShouldBe(expectedExitCode, text);
      return text;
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

    private sealed class TagFilterSink : ITestResultSink
    {
      public List<TestNodeInfo> Results { get; } = [];

      public string? FilterLabel { get; private set; }

      public Task OnTestDiscoveredAsync(TestNodeInfo node) => Task.CompletedTask;

      public Task OnTestStartedAsync(TestNodeInfo node) => Task.CompletedTask;

      public Task OnTestCompletedAsync(TestNodeInfo node)
      {
        Results.Add(node);
        return Task.CompletedTask;
      }

      public Task OnRunStartedAsync(string className, string? filterTag = null)
      {
        FilterLabel = filterTag;
        return Task.CompletedTask;
      }

      public Task OnRunCompletedAsync(TestRunStats stats, IReadOnlyList<TestNodeInfo> results) =>
        Task.CompletedTask;
    }
  }
}
