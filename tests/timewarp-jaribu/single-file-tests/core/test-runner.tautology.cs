#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:project $(SourceDirectory)timewarp-jaribu-testing-platform/timewarp-jaribu-testing-platform.csproj
#:project $(TestsDirectory)timewarp-jaribu/tautology-fixture/tautology-fixture.csproj
#:include test-runner.tautology.fixtures.cs

#region Purpose
// Proves coverage, prove mode, strict failures, known tautologies, and the analyzer pre-filter.
#endregion

#region Design
// The fixture assembly is woven. Add calls Scale. The implied claim is the
// most specific direct call. A later getter, a trailing Dispose, and a reset
// are not the claim. A [Timeout] test that calls nothing covers nothing.
// A test that catches the break and then asserts a constant still passes, so the
// claim is unproven while coverage is non-zero.
// The analyzer fixture builds with warnings as errors off. The build log is the assertion.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace Tautology_
{
  using System.Reflection;
  using Microsoft.Testing.Platform.CommandLine;
  using Microsoft.Testing.Platform.Extensions.CommandLine;
  using Microsoft.Testing.Platform.Extensions;
  using Microsoft.Testing.Platform.Extensions.Messages;
  using Microsoft.Testing.Platform.Messages;
  using Microsoft.Testing.Platform.TestHost;
  using TautologyFixture;
  using TimeWarp.Amuru;
  using TimeWarp.Jaribu.TestingPlatform;

  [TestTag("Core")]
  public class Detector_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Detector_Given_>();

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Add_Should_ProveTheExplicitClaim()
    {
      TautologyCollectingSink tautologyCollectingSink = new();
      TestRunStats testRunStats = await RunTestsAsync<Explicit_Given_>(
        tautologyCollectingSink,
        new TestRunOptions { TautologyOptions = new TautologyOptions(CollectCoverage: true, Prove: true) });

      TautologyFinding tautologyFinding = testRunStats.TautologyFindings.ShouldHaveSingleItem();
      tautologyFinding.Violation.ShouldBeFalse();
      tautologyFinding.Proven.ShouldBe(1);
      tautologyFinding.Covered.ShouldBeGreaterThan(0);
      tautologyFinding.Rule.ShouldContain(nameof(TautologySubject.Add));
      tautologyCollectingSink.Results[0].State.ShouldBe(TestNodeState.Passed);
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Add_Should_ImplyTheDirectCall()
    {
      TestRunStats testRunStats = await RunTestsAsync<Inferred_Given_>(
        new TautologyCollectingSink(),
        new TestRunOptions { TautologyOptions = new TautologyOptions(CollectCoverage: true, Prove: true) });

      TautologyFinding tautologyFinding = testRunStats.TautologyFindings.ShouldHaveSingleItem();
      tautologyFinding.Violation.ShouldBeFalse();
      tautologyFinding.Rule.ShouldContain("TautologySubject.Add");
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Add_Should_IgnoreATrailingGetter()
    {
      TestRunStats testRunStats = await RunTestsAsync<TrailingGetter_Given_>(
        new TautologyCollectingSink(),
        new TestRunOptions { TautologyOptions = new TautologyOptions(CollectCoverage: true, Prove: true) });

      TautologyFinding tautologyFinding = testRunStats.TautologyFindings.ShouldHaveSingleItem();
      tautologyFinding.Violation.ShouldBeFalse();
      tautologyFinding.Rule.ShouldContain("TautologySubject.Add");
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Sum_Should_CoverAGenericParameter()
    {
      TestRunStats testRunStats = await RunTestsAsync<Generic_Given_>(
        new TautologyCollectingSink(),
        new TestRunOptions { TautologyOptions = new TautologyOptions(CollectCoverage: true, Prove: true) });

      TautologyFinding tautologyFinding = testRunStats.TautologyFindings.ShouldHaveSingleItem();
      tautologyFinding.Covered.ShouldBeGreaterThan(0);
      tautologyFinding.Proven.ShouldBe(1);
      tautologyFinding.Rule.ShouldContain(nameof(TautologySubject.Sum));
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Value_Should_ProveTheProperty()
    {
      TestRunStats testRunStats = await RunTestsAsync<Property_Given_>(
        new TautologyCollectingSink(),
        new TestRunOptions { TautologyOptions = new TautologyOptions(CollectCoverage: true, Prove: true) });

      TautologyFinding tautologyFinding = testRunStats.TautologyFindings.ShouldHaveSingleItem();
      tautologyFinding.Violation.ShouldBeFalse();
      tautologyFinding.Proven.ShouldBe(1);
      tautologyFinding.Rule.ShouldContain(nameof(Reading.Value));
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Item_Should_ProveTheClosedGeneric()
    {
      TestRunStats testRunStats = await RunTestsAsync<ClosedGeneric_Given_>(
        new TautologyCollectingSink(),
        new TestRunOptions { TautologyOptions = new TautologyOptions(CollectCoverage: true, Prove: true) });

      TautologyFinding tautologyFinding = testRunStats.TautologyFindings.ShouldHaveSingleItem();
      tautologyFinding.Violation.ShouldBeFalse();
      tautologyFinding.Proven.ShouldBe(1);
      tautologyFinding.Rule.ShouldContain("Slot`1.Item");
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Missing_Should_NameTheUnknownClaim()
    {
      TestRunStats testRunStats = await RunTestsAsync<Unknown_Given_>(
        new TautologyCollectingSink(),
        new TestRunOptions { TautologyOptions = new TautologyOptions(CollectCoverage: true, Prove: true) });

      TautologyFinding tautologyFinding = testRunStats.TautologyFindings.ShouldHaveSingleItem();
      tautologyFinding.Violation.ShouldBeTrue();
      tautologyFinding.Reason.ShouldContain("matches no method");
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Scale_Should_StayRecordedAfterANestedRun()
    {
      TestRunStats testRunStats = await RunTestsAsync<Nested_Given_>(
        new TautologyCollectingSink(),
        new TestRunOptions { TautologyOptions = new TautologyOptions(CollectCoverage: true, Prove: true) });

      TautologyFinding tautologyFinding = testRunStats.TautologyFindings.ShouldHaveSingleItem();
      tautologyFinding.Covered.ShouldBeGreaterThan(0);
      tautologyFinding.Rule.ShouldContain(nameof(TautologySubject.Scale));
      tautologyFinding.Proven.ShouldBe(1);
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Add_Should_StayUnprovenWhenTheResultIsDiscarded()
    {
      TestRunStats testRunStats = await RunTestsAsync<Discarded_Given_>(
        new TautologyCollectingSink(),
        new TestRunOptions { TautologyOptions = new TautologyOptions(CollectCoverage: true, Prove: true) });

      TautologyFinding tautologyFinding = testRunStats.TautologyFindings.ShouldHaveSingleItem();
      tautologyFinding.Covered.ShouldBeGreaterThan(0);
      tautologyFinding.Proven.ShouldBe(0);
      tautologyFinding.Violation.ShouldBeTrue();
      tautologyFinding.Reason.ShouldContain("Unproven");
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Parse_Should_IgnoreATrailingUsing()
    {
      TestRunStats testRunStats = await RunTestsAsync<Using_Given_>(
        new TautologyCollectingSink(),
        new TestRunOptions { TautologyOptions = new TautologyOptions(CollectCoverage: true, Prove: true) });

      TautologyFinding tautologyFinding = testRunStats.TautologyFindings.ShouldHaveSingleItem();
      tautologyFinding.Violation.ShouldBeFalse();
      tautologyFinding.Proven.ShouldBe(1);
      tautologyFinding.Rule.ShouldContain("Parser.Parse");
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Add_Should_IgnoreAFinallyReset()
    {
      TestRunStats testRunStats = await RunTestsAsync<FinallyReset_Given_>(
        new TautologyCollectingSink(),
        new TestRunOptions { TautologyOptions = new TautologyOptions(CollectCoverage: true, Prove: true) });

      TautologyFinding tautologyFinding = testRunStats.TautologyFindings.ShouldHaveSingleItem();
      tautologyFinding.Violation.ShouldBeFalse();
      tautologyFinding.Proven.ShouldBe(1);
      tautologyFinding.Rule.ShouldContain("TautologySubject.Add");
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Add_Should_IgnoreABracketingReset()
    {
      TestRunStats testRunStats = await RunTestsAsync<BracketReset_Given_>(
        new TautologyCollectingSink(),
        new TestRunOptions { TautologyOptions = new TautologyOptions(CollectCoverage: true, Prove: true) });

      TautologyFinding tautologyFinding = testRunStats.TautologyFindings.ShouldHaveSingleItem();
      tautologyFinding.Violation.ShouldBeFalse();
      tautologyFinding.Proven.ShouldBe(1);
      tautologyFinding.Rule.ShouldContain("TautologySubject.Add");
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Timeout_Should_CoverNothing()
    {
      _ = TautologySubject.Scale(0);
      TestRunStats testRunStats = await RunTestsAsync<Timeout_Given_>(
        new TautologyCollectingSink(),
        new TestRunOptions { TautologyOptions = new TautologyOptions(CollectCoverage: true) });

      TautologyFinding tautologyFinding = testRunStats.TautologyFindings.ShouldHaveSingleItem();
      tautologyFinding.Covered.ShouldBe(0);
      tautologyFinding.Rule.ShouldBe("coverage");
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Constant_Should_BeZeroCoverage()
    {
      _ = TautologySubject.Scale(0);
      TestRunStats testRunStats = await RunTestsAsync<Constant_Given_>(
        new TautologyCollectingSink(),
        new TestRunOptions { TautologyOptions = new TautologyOptions(CollectCoverage: true) });

      TautologyFinding tautologyFinding = testRunStats.TautologyFindings.ShouldHaveSingleItem();
      tautologyFinding.Covered.ShouldBe(0);
      tautologyFinding.Rule.ShouldBe("coverage");
      tautologyFinding.Violation.ShouldBeTrue();
      tautologyFinding.Location.ShouldContain(":");
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task StrictZeroCoverage_Should_FailTheRun()
    {
      _ = TautologySubject.Scale(0);
      TautologyCollectingSink tautologyCollectingSink = new();
      TestRunStats testRunStats = await RunTestsAsync<Constant_Given_>(
        tautologyCollectingSink,
        new TestRunOptions { TautologyOptions = new TautologyOptions(CollectCoverage: true, Strict: true) });

      testRunStats.Success.ShouldBeFalse();
      tautologyCollectingSink.Results[0].State.ShouldBe(TestNodeState.Failed);
      tautologyCollectingSink.Results[0].Exception.ShouldBeOfType<TautologyException>();
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task KnownTautology_Should_StayPassingUnderStrict()
    {
      TestRunStats testRunStats = await RunTestsAsync<Known_Given_>(
        new TautologyCollectingSink(),
        new TestRunOptions { TautologyOptions = new TautologyOptions(CollectCoverage: true, Prove: true, Strict: true) });

      TautologyFinding tautologyFinding = testRunStats.TautologyFindings.ShouldHaveSingleItem();
      tautologyFinding.Known.ShouldBeTrue();
      tautologyFinding.Violation.ShouldBeFalse();
      tautologyFinding.Reason.ShouldBe("compile-only smoke");
      testRunStats.Success.ShouldBeTrue();
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task MissingClaim_Should_ViolateWhenRequired()
    {
      _ = TautologySubject.Scale(0);
      TestRunStats testRunStats = await RunTestsAsync<Inferred_Given_>(
        new TautologyCollectingSink(),
        new TestRunOptions { TautologyOptions = new TautologyOptions(RequireClaims: true) });

      TautologyFinding tautologyFinding = testRunStats.TautologyFindings.ShouldHaveSingleItem();
      tautologyFinding.Violation.ShouldBeTrue();
      tautologyFinding.Reason.ShouldContain("Missing [Proves]");
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTests))]
    public static async Task Report_Should_RankTheUnprovenTestFirst()
    {
      using TestTerminal testTerminal = new();
      int exitCode = await RunTests<Rank_Given_>(
        new TestRunOptions { Terminal = testTerminal, TautologyOptions = new TautologyOptions(CollectCoverage: true, Prove: true) });

      exitCode.ShouldBe(0);
      string text = testTerminal.Output;
      int report = text.IndexOf("Tautology report (worst first)", StringComparison.Ordinal);
      report.ShouldBeGreaterThanOrEqualTo(0);
      string ranked = text[report..];
      int unproven = ranked.IndexOf("Discard_Should", StringComparison.Ordinal);
      int proven = ranked.IndexOf("Keep_Should", StringComparison.Ordinal);
      unproven.ShouldBeGreaterThanOrEqualTo(0);
      proven.ShouldBeGreaterThan(unproven);
      text.ShouldContain("kills/s=");
      await Task.CompletedTask;
    }

    [Proves(typeof(TautologyReport), nameof(TautologyReport.Rank))]
    public static async Task Rank_Should_PutViolationsAheadOfSlowerProofs()
    {
      TautologyFinding slowProofTautologyFinding = new(
        "proof", "claim:Slow", "Proved 1 claim(s).", "file:1", 1, 1, 5, 0.2, false, false);
      TautologyFinding unprovenTautologyFinding = new(
        "gap", "claim:Gap", "Unproven: Gap.", "file:2", 1, 0, 0.1, 0, true, false);

      IReadOnlyList<TautologyFinding> ranked = TautologyReport.Rank([slowProofTautologyFinding, unprovenTautologyFinding]);
      ranked[0].TestId.ShouldBe("gap");
      ranked[1].TestId.ShouldBe("proof");
      await Task.CompletedTask;
    }

    [Proves(typeof(TautologyFinding), nameof(TautologyFinding.Rule))]
    public static async Task Mtp_Should_PublishTheScore()
    {
      RecordingBus recordingBus = new();
      MtpSink mtpSink = new(new FakeProducer(), recordingBus, new SessionUid("session"));
      TautologyFinding tautologyFinding = new(
        "Tautology_.Mtp.Score",
        "claim:TautologyFixture.TautologySubject.Add",
        "Proved 1 claim(s).",
        "file:10",
        2,
        1,
        0.5,
        2,
        false,
        false);
      await mtpSink.OnTestCompletedAsync(new TestNodeInfo(
        tautologyFinding.TestId,
        "Score",
        TestNodeState.Passed,
        TimeSpan.FromMilliseconds(10),
        Tautology: tautologyFinding));

      TestNodeUpdateMessage testNodeUpdateMessage = recordingBus.Messages.ShouldHaveSingleItem();
      string? rule = Metadata(testNodeUpdateMessage, "jaribu.tautology.rule");
      rule.ShouldBe(tautologyFinding.Rule);
      Metadata(testNodeUpdateMessage, "jaribu.tautology.covered").ShouldBe("2");
      Metadata(testNodeUpdateMessage, "jaribu.tautology.proven").ShouldBe("1");
      Metadata(testNodeUpdateMessage, "jaribu.tautology.location").ShouldBe("file:10");
      await Task.CompletedTask;
    }

    public static async Task Options_Should_ExposeProveAndStrict()
    {
      JaribuCommandLineOptionsProvider jaribuCommandLineOptionsProvider = new();
      IReadOnlyCollection<CommandLineOption> options = jaribuCommandLineOptionsProvider.GetCommandLineOptions();
      options.Select(commandLineOption => commandLineOption.Name).ShouldContain(JaribuCommandLineOptionsProvider.ProveOption);
      options.Select(commandLineOption => commandLineOption.Name).ShouldContain(JaribuCommandLineOptionsProvider.StrictTautologyOption);
      options.Select(commandLineOption => commandLineOption.Name).ShouldContain(JaribuCommandLineOptionsProvider.PerTestCoverageOption);
      options.Select(commandLineOption => commandLineOption.Name).ShouldContain(JaribuCommandLineOptionsProvider.RequireClaimsOption);
      await Task.CompletedTask;
    }

    public static async Task Analyzer_Should_FlagOnlyThePositiveRules()
    {
      string root = FindRepoRoot();
      string project = Path.Combine(
        root,
        "tests",
        "timewarp-jaribu",
        "tautology-analyzer-fixture",
        "tautology-analyzer-fixture.csproj");
      CommandOutput commandOutput = await DotNet.Build()
        .WithProject(project)
        .WithNoIncremental()
        .WithNoLogo()
        .WithWorkingDirectory(root)
        .WithNoValidation()
        .CaptureAsync();

      string text = commandOutput.Combined;
      text.ShouldContain("JARIBU1001");
      text.ShouldContain("JARIBU1002");
      text.ShouldContain("JARIBU1003");
      text.ShouldContain("JARIBU1004");
      text.ShouldContain("Contains_Should_FlagNoAssertion");
      text.ShouldContain("NamespacedEmpty_Should_Flag");
      text.ShouldContain("'Empty_Should_Flag'");
      text.ShouldContain("Test compares 'value' with itself");
      text.ShouldContain("Test compares 'expected' with itself");
      text.ShouldNotContain("negative.cs(");
      text.ShouldNotContain("'Compute_Should_NotFlag'");
      text.ShouldNotContain("'Known_Should_NotFlag'");
      text.ShouldNotContain("'Reassigned_Should_NotFlag'");
      text.ShouldNotContain("'Incremented_Should_NotFlag'");
      text.ShouldNotContain("'Throw_Should_NotFlag'");
      text.ShouldNotContain("'QualifiedKnown_Should_NotFlag'");
      text.ShouldNotContain("'Generic_Should_NotFlag'");
      text.ShouldNotContain("'LoopAssigned_Should_NotFlag'");
      text.ShouldNotContain("Test compares 'claim' with itself");
      text.ShouldNotContain("Test compares 'root' with itself");
      text.ShouldNotContain("Test asserts -42");
      text.ShouldNotContain("Test asserts 17");
      text.ShouldNotContain("Test asserts true");
      await Task.CompletedTask;
    }

    private static string? Metadata(TestNodeUpdateMessage testNodeUpdateMessage, string key)
    {
      foreach (IProperty property in testNodeUpdateMessage.TestNode.Properties)
      {
        if (property is TestMetadataProperty testMetadataProperty && testMetadataProperty.Key == key)
        {
          return testMetadataProperty.Value;
        }
      }

      return null;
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

    private sealed class RecordingBus : IMessageBus
    {
      public List<TestNodeUpdateMessage> Messages { get; } = [];

      public Task PublishAsync(IDataProducer dataProducer, IData data)
      {
        if (data is TestNodeUpdateMessage testNodeUpdateMessage)
        {
          Messages.Add(testNodeUpdateMessage);
        }

        return Task.CompletedTask;
      }
    }

    private sealed class FakeProducer : IDataProducer
    {
      public string Uid => "test-runner.tautology";

      public string Version => "1";

      public string DisplayName => "test-runner.tautology";

      public string Description => "records MTP messages";

      public Type[] DataTypesProduced => [typeof(TestNodeUpdateMessage)];

      public Task<bool> IsEnabledAsync() => Task.FromResult(true);
    }
  }

  internal sealed class TautologyCollectingSink : ITestResultSink
  {
    public List<TestNodeInfo> Results { get; } = [];

    public Task OnTestDiscoveredAsync(TestNodeInfo node) => Task.CompletedTask;

    public Task OnTestStartedAsync(TestNodeInfo node) => Task.CompletedTask;

    public Task OnTestCompletedAsync(TestNodeInfo node)
    {
      Results.Add(node);
      return Task.CompletedTask;
    }

    public Task OnRunStartedAsync(string className, string? filterTag = null) => Task.CompletedTask;

    public Task OnRunCompletedAsync(TestRunStats stats, IReadOnlyList<TestNodeInfo> results) => Task.CompletedTask;
  }
}
