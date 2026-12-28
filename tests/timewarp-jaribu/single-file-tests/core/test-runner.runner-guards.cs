#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:include ../test-runner.helpers.cs

#region Purpose
// Covers discovery of open generics, the RunAllTests registration snapshot,
// Cancelled counting as a failing state, null guards on sinks and attributes,
// and a rejected attribute reported as an Error node, including a class tag miss.
#endregion

#region Design
// The snapshot meta-test swaps the live registration list and calls RunAllTests.
// It restores the previous list before returning. RunAllTests and the MTP host
// each hold their own snapshot, so the swap does not drop later classes.

// Child-process probes under fixtures register their own classes outside the CI suite.
// RejectedAttributeFixture.NullSkip_Should_NotRun deliberately passes null
// to Skip. Attribute arguments cannot use the null-forgiving operator.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  [TestTag("Jaribu")]
  public class RunnerGuards_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<RunnerGuards_Given_>();

    public static async Task Discovery_Should_OmitNonQualifyingMethods()
    {
      List<string> names =
      [
        .. TestRunner.DiscoverTests(typeof(OpenGenericDiscoveryFixture)).Select(methodInfo => methodInfo.Name)
      ];

      names.ShouldContain(nameof(OpenGenericDiscoveryFixture.ClosedMethod_Should_Run));
      names.ShouldNotContain(nameof(OpenGenericDiscoveryFixture.OpenMethod_Should_NotBeDiscovered));
      names.ShouldNotContain(nameof(OpenGenericDiscoveryFixture.NonQualifyingMethod_Should_BeSkipped));
      names.ShouldNotContain(nameof(OpenGenericDiscoveryFixture.ValueTask_Should_NotRunUntilSupported));
      names.Count.ShouldBe(1);

      RunnerCollectingSink runnerCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<OpenGenericDiscoveryFixture>(runnerCollectingSink);
      testRunStats.Success.ShouldBeTrue();
      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.TotalTests.ShouldBe(1);
      testRunStats.SignatureWarnings.Any(warning =>
        warning.Contains(nameof(OpenGenericDiscoveryFixture.ValueTask_Should_NotRunUntilSupported), StringComparison.Ordinal))
        .ShouldBeTrue();
      testRunStats.SignatureWarnings.Any(warning =>
        warning.Contains(nameof(OpenGenericDiscoveryFixture.OpenMethod_Should_NotBeDiscovered), StringComparison.Ordinal))
        .ShouldBeTrue();
      testRunStats.SignatureWarnings.Any(warning =>
        warning.Contains(nameof(OpenGenericDiscoveryFixture.NonQualifyingMethod_Should_BeSkipped), StringComparison.Ordinal))
        .ShouldBeTrue();
    }

    public static async Task VoidTests_Should_WarnOnceAndFailWhenStrict()
    {
      using TimeWarp.Terminal.TestTerminal testTerminal = new();
      using TerminalSink terminalSink = new(testTerminal);
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<VoidSignatureFixture>(terminalSink);
      testRunStats.Success.ShouldBeTrue();
      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.SignatureWarnings.Count.ShouldBe(2);
      foreach (string warning in testRunStats.SignatureWarnings)
      {
        testTerminal.Output.ShouldContain(warning);
      }

      RunnerCollectingSink runnerCollectingSink = new();
      TestRunStats strictTestRunStats = await TestRunner.RunTestsAsync<VoidSignatureFixture>(
        runnerCollectingSink, new TestRunOptions { StrictSignatures = true });
      strictTestRunStats.Success.ShouldBeFalse();
      strictTestRunStats.FailedCount.ShouldBe(2);
      foreach (string name in new[] { nameof(VoidSignatureFixture.Input_Should_Run), nameof(VoidSignatureBase.Base_Should_Run) })
      {
        testRunStats.SignatureWarnings.Count(warning => warning.Contains(name, StringComparison.Ordinal)).ShouldBe(1);
        runnerCollectingSink.Results.Single(testNodeInfo => testNodeInfo.DisplayName == name).State.ShouldBe(TestNodeState.Error);
      }
    }

    public static async Task RunAllTests_Should_IgnoreRegistrationEditsDuringRun()
    {
      RegistrationSnapshotSentinel.Runs = 0;
      RegistrationSnapshotOther.Runs = 0;
      await RunnerTestHelper.WithIsolatedRegistryAsync(async () =>
      {
        TestRunner.RegisterTests<RegistrationSnapshotSentinel>();
        TestRunner.RegisterTests<RegistrationSnapshotMutator>();

        int exitCode = await TestRunner.RunAllTests();

        exitCode.ShouldBe(0);
        RegistrationSnapshotSentinel.Runs.ShouldBe(1);
        RegistrationSnapshotOther.Runs.ShouldBe(0);
      });
    }

    public static async Task Cancelled_Should_CountAsFailure()
    {
      TestRunStats.IsFailingState(TestNodeState.Cancelled).ShouldBeTrue();
      TestRunStats.IsFailingState(TestNodeState.Failed).ShouldBeTrue();
      TestRunStats.IsFailingState(TestNodeState.Error).ShouldBeTrue();
      TestRunStats.IsFailingState(TestNodeState.Timeout).ShouldBeTrue();
      TestRunStats.IsFailingState(TestNodeState.Passed).ShouldBeFalse();
      TestRunStats.IsFailingState(TestNodeState.Skipped).ShouldBeFalse();

      TestNodeInfo[] nodes =
      [
        new("passed", "passed", TestNodeState.Passed),
        new("cancelled", "cancelled", TestNodeState.Cancelled)
      ];
      int passedCount = nodes.Count(testNodeInfo => testNodeInfo.State == TestNodeState.Passed);
      int failedCount = nodes.Count(testNodeInfo => TestRunStats.IsFailingState(testNodeInfo.State));
      int skippedCount = nodes.Count(testNodeInfo => testNodeInfo.State == TestNodeState.Skipped);
      TestRunStats testRunStats = new(
        "Cancelled",
        DateTimeOffset.Now,
        TimeSpan.Zero,
        passedCount,
        failedCount,
        skippedCount);
      testRunStats.FailedCount.ShouldBe(1);
      testRunStats.Success.ShouldBeFalse();
      testRunStats.TotalTests.ShouldBe(2);
      await Task.CompletedTask;
    }

    public static async Task NullArguments_Should_Throw()
    {
      Should.Throw<ArgumentNullException>(() => new SkipAttribute(null!));
      new SkipAttribute(string.Empty).Reason.ShouldBe(string.Empty);
      new SkipAttribute(" ").Reason.ShouldBe(" ");
      Should.Throw<ArgumentNullException>(() => new TestTagAttribute(null!));
      new TestTagAttribute(string.Empty).Tag.ShouldBe(string.Empty);
      new TestTagAttribute(" ").Tag.ShouldBe(" ");
      new InputAttribute(null).Parameters.ShouldBe([null]);
      InputAttribute inputAttribute = new(null, 1);
      inputAttribute.Parameters.Length.ShouldBe(2);
      inputAttribute.Parameters[0].ShouldBeNull();

      Should.Throw<ArgumentNullException>(() => NullSink.Instance.OnTestDiscoveredAsync(null!));
      Should.Throw<ArgumentNullException>(() => NullSink.Instance.OnTestStartedAsync(null!));
      Should.Throw<ArgumentNullException>(() => NullSink.Instance.OnTestCompletedAsync(null!));
      Should.Throw<ArgumentNullException>(() => NullSink.Instance.OnRunStartedAsync(null!));
      TestRunStats testRunStats = new("C", DateTimeOffset.UnixEpoch, TimeSpan.Zero, 0, 0, 0);
      Should.Throw<ArgumentNullException>(() => NullSink.Instance.OnRunCompletedAsync(null!, []));
      Should.Throw<ArgumentNullException>(() => NullSink.Instance.OnRunCompletedAsync(testRunStats, null!));

      using TerminalSink terminalSink = new();
      Should.Throw<ArgumentNullException>(() => terminalSink.OnTestDiscoveredAsync(null!));
      Should.Throw<ArgumentNullException>(() => terminalSink.OnRunStartedAsync(null!));
      Should.Throw<ArgumentNullException>(() => terminalSink.OnRunCompletedAsync(testRunStats, null!));
      await Task.CompletedTask;
    }

    public static async Task RejectedAttribute_Should_FailTheRun()
    {
      RejectedAttributeFixture.GoodRuns = 0;
      RunnerCollectingSink currentRunnerCollectingSink = new();
      TestRunStats currentTestRunStats = await TestRunner.RunTestsAsync<RejectedAttributeFixture>(currentRunnerCollectingSink);
      currentTestRunStats.PassedCount.ShouldBe(1);
      currentTestRunStats.FailedCount.ShouldBe(2);
      currentTestRunStats.SkippedCount.ShouldBe(1);
      currentTestRunStats.Success.ShouldBeFalse();
      RejectedAttributeFixture.GoodRuns.ShouldBe(1);

      TestNodeInfo timeoutErrorTestNodeInfo = currentRunnerCollectingSink.Results.Single(
        testNodeInfo => testNodeInfo.DisplayName == nameof(RejectedAttributeFixture.ZeroTimeout_Should_NotRun));
      timeoutErrorTestNodeInfo.State.ShouldBe(TestNodeState.Error);
      timeoutErrorTestNodeInfo.Message.ShouldNotBeNull();
      timeoutErrorTestNodeInfo.Message.ShouldContain(nameof(TimeoutAttribute));

      TestNodeInfo skipErrorTestNodeInfo = currentRunnerCollectingSink.Results.Single(
        testNodeInfo => testNodeInfo.DisplayName == nameof(RejectedAttributeFixture.NullSkip_Should_NotRun));
      skipErrorTestNodeInfo.State.ShouldBe(TestNodeState.Error);
      skipErrorTestNodeInfo.Message.ShouldNotBeNull();
      skipErrorTestNodeInfo.Message.ShouldContain(nameof(SkipAttribute));

      TestNodeInfo skippedTestNodeInfo = currentRunnerCollectingSink.Results.Single(testNodeInfo => testNodeInfo.State == TestNodeState.Skipped);
      skippedTestNodeInfo.DisplayName.ShouldBe(nameof(RejectedAttributeFixture.EmptySkip_Should_Skip));
      skippedTestNodeInfo.Message.ShouldBe(string.Empty);

      System.Reflection.MethodInfo methodInfo = typeof(RejectedAttributeFixture)
        .GetMethod(nameof(RejectedAttributeFixture.ZeroTimeout_Should_NotRun))!;
      TestNodeInfo singleTestNodeInfo = await TestRunner.RunSingleTestAsync(typeof(RejectedAttributeFixture), methodInfo);
      singleTestNodeInfo.State.ShouldBe(TestNodeState.Error);
      singleTestNodeInfo.Message.ShouldNotBeNull();
      singleTestNodeInfo.Message.ShouldContain(nameof(TimeoutAttribute));

      int exitCode = await TestRunner.RunTests<RejectedAttributeFixture>();
      exitCode.ShouldBe(1);
      RejectedAttributeFixture.GoodRuns.ShouldBe(2);

      ClassTimeoutFixture.Runs = 0;
      RunnerCollectingSink classSinkRunnerCollectingSink = new();
      TestRunStats classStatsTestRunStats = await TestRunner.RunTestsAsync<ClassTimeoutFixture>(classSinkRunnerCollectingSink);
      classStatsTestRunStats.Success.ShouldBeFalse();
      classStatsTestRunStats.PassedCount.ShouldBe(0);
      classStatsTestRunStats.FailedCount.ShouldBe(1);
      ClassTimeoutFixture.Runs.ShouldBe(0);
      TestNodeInfo classErrorTestNodeInfo = classSinkRunnerCollectingSink.Results.Single();
      classErrorTestNodeInfo.State.ShouldBe(TestNodeState.Error);
      classErrorTestNodeInfo.Message.ShouldNotBeNull();
      classErrorTestNodeInfo.Message.ShouldContain(nameof(TimeoutAttribute));
      classErrorTestNodeInfo.Message.ShouldContain("the class");
    }

    public static async Task RejectedAttribute_OnTagMiss_Should_FailTheRun()
    {
      ClassTagMissRejectionFixture.Runs = 0;
      MethodTagMissRejectionFixture.Runs = 0;
      RunnerCollectingSink classSinkRunnerCollectingSink = new();
      TestRunStats classStatsTestRunStats = await TestRunner.RunTestsAsync<ClassTagMissRejectionFixture>(
        classSinkRunnerCollectingSink,
        new TestRunOptions { IncludeTags = ["B"] });
      classStatsTestRunStats.Success.ShouldBeFalse();
      classStatsTestRunStats.PassedCount.ShouldBe(0);
      classStatsTestRunStats.FailedCount.ShouldBe(1);
      classStatsTestRunStats.SkippedCount.ShouldBe(0);
      ClassTagMissRejectionFixture.Runs.ShouldBe(0);

      TestNodeInfo classErrorTestNodeInfo = classSinkRunnerCollectingSink.Results.Single(
        testNodeInfo => testNodeInfo.DisplayName == nameof(ClassTagMissRejectionFixture.ZeroTimeout_Should_NotRun));
      classErrorTestNodeInfo.State.ShouldBe(TestNodeState.Error);
      classErrorTestNodeInfo.Message.ShouldNotBeNull();
      classErrorTestNodeInfo.Message.ShouldContain(nameof(TimeoutAttribute));

      classSinkRunnerCollectingSink.Results.Count.ShouldBe(1);

      int classExit = await TestRunner.RunTests<ClassTagMissRejectionFixture>(new TestRunOptions { IncludeTags = ["B"] });
      classExit.ShouldBe(1);
      ClassTagMissRejectionFixture.Runs.ShouldBe(0);

      RunnerCollectingSink methodSinkRunnerCollectingSink = new();
      TestRunStats methodStatsTestRunStats = await TestRunner.RunTestsAsync<MethodTagMissRejectionFixture>(
        methodSinkRunnerCollectingSink,
        new TestRunOptions { IncludeTags = ["B"] });
      methodStatsTestRunStats.Success.ShouldBeFalse();
      methodStatsTestRunStats.PassedCount.ShouldBe(1);
      methodStatsTestRunStats.FailedCount.ShouldBe(1);
      methodStatsTestRunStats.SkippedCount.ShouldBe(0);
      MethodTagMissRejectionFixture.Runs.ShouldBe(1);

      TestNodeInfo methodErrorTestNodeInfo = methodSinkRunnerCollectingSink.Results.Single(
        testNodeInfo => testNodeInfo.DisplayName == nameof(MethodTagMissRejectionFixture.ZeroTimeout_Should_NotRun));
      methodErrorTestNodeInfo.State.ShouldBe(TestNodeState.Error);
      methodErrorTestNodeInfo.Message.ShouldNotBeNull();
      methodErrorTestNodeInfo.Message.ShouldContain(nameof(TimeoutAttribute));

      TestNodeInfo methodPassTestNodeInfo = methodSinkRunnerCollectingSink.Results.Single(testNodeInfo => testNodeInfo.State == TestNodeState.Passed);
      methodPassTestNodeInfo.DisplayName.ShouldBe(nameof(MethodTagMissRejectionFixture.Sibling_Should_Pass));

      int methodExit = await TestRunner.RunTests<MethodTagMissRejectionFixture>(new TestRunOptions { IncludeTags = ["B"] });
      methodExit.ShouldBe(1);
      MethodTagMissRejectionFixture.Runs.ShouldBe(2);
    }

    public static async Task CiLists_Should_IncludeEveryRegisteredSuite()
    {
      DirectoryInfo? directoryInfo = new(Directory.GetCurrentDirectory());
      while (directoryInfo is not null && !File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-jaribu.slnx")))
      {
        directoryInfo = directoryInfo.Parent;
      }

      directoryInfo.ShouldNotBeNull();
      string tests = Path.Combine(directoryInfo.FullName, "tests", "timewarp-jaribu");
      string runners = Path.Combine(tests, "multi-file-runners");
      string[] lists =
      [
        Path.Combine(runners, "ci-safe-tests.props"),
        Path.Combine(runners, "ci-runner", "Directory.Build.props"),
        Path.Combine(runners, "mtp-runner", "timewarp-jaribu-tests-mtp.csproj")
      ];
      HashSet<string> compiled = [];
      foreach (string list in lists)
      {
        string directory = Path.GetDirectoryName(list)!;
        foreach (System.Xml.Linq.XElement xElement in System.Xml.Linq.XDocument.Load(list).Descendants("Compile"))
        {
          if ((string?)xElement.Attribute("Include") is string include)
          {
            string path = include.Replace("$(MSBuildThisFileDirectory)", directory + "/", StringComparison.Ordinal);
            compiled.Add(Path.GetFullPath(path.Replace('\\', '/'), directory));
          }
        }
      }

      string suites = Path.Combine(tests, "single-file-tests");
      List<string> missing = [];
      foreach (string file in Directory.EnumerateFiles(suites, "*.cs", SearchOption.AllDirectories))
      {
        string relative = Path.GetRelativePath(suites, file);
        if (relative.Split(Path.DirectorySeparatorChar).Contains("fixtures") || compiled.Contains(file))
        {
          continue;
        }

        string source = await File.ReadAllTextAsync(file);
        if (source.Contains("RegisterTests<", StringComparison.Ordinal))
        {
          missing.Add(relative);
        }
      }

      missing.ShouldBeEmpty();
    }
  }

  public class VoidSignatureBase
  {
    public static void Base_Should_Run() { }
  }

  public class VoidSignatureFixture : VoidSignatureBase
  {
    public static Task Real() => Task.CompletedTask;
    public static void Input_Should_Run(int value) => ArgumentOutOfRangeException.ThrowIfNegative(value);
    public static void Helper() { }
    public static void Missing_Should_() { }
    public static void _Should_Missing() { }
  }

  public class OpenGenericDiscoveryFixture
  {
    public static async Task ClosedMethod_Should_Run()
    {
      await Task.CompletedTask;
    }

    public static async Task OpenMethod_Should_NotBeDiscovered<T>()
    {
      await Task.CompletedTask;
    }

    public static void NonQualifyingMethod_Should_BeSkipped()
    {
    }

    private static async Task PrivateMethod_Should_BeSkipped()
    {
      await Task.CompletedTask;
    }

    public static ValueTask ValueTask_Should_NotRunUntilSupported()
    {
      return ValueTask.CompletedTask;
    }
  }

  public class RegistrationSnapshotSentinel
  {
    public static int Runs;

    public static async Task OnlyTest()
    {
      Runs++;
      await Task.CompletedTask;
    }
  }

  public class RegistrationSnapshotMutator
  {
    public static async Task OnlyTest()
    {
      TestRunner.ClearRegisteredTests();
      TestRunner.RegisterTests<RegistrationSnapshotOther>();
      await Task.CompletedTask;
    }
  }

#nullable disable
  public class RejectedAttributeFixture
  {
    public static int GoodRuns;

    public static async Task Good_Should_Pass()
    {
      GoodRuns++;
      await Task.CompletedTask;
    }

    [Skip("")]
    public static async Task EmptySkip_Should_Skip()
    {
      throw new InvalidOperationException("empty skip must not run");
    }

    [Skip(null)]
    public static async Task NullSkip_Should_NotRun()
    {
      throw new InvalidOperationException("null skip must not run");
    }

    [Timeout(0)]
    public static async Task ZeroTimeout_Should_NotRun()
    {
      throw new InvalidOperationException("rejected timeout must not run");
    }
  }
#nullable restore

  [Timeout(0)]
  public class ClassTimeoutFixture
  {
    public static int Runs;

    public static async Task Good_Should_NotRun()
    {
      Runs++;
      await Task.CompletedTask;
    }
  }

  [TestTag("A")]
  public class ClassTagMissRejectionFixture
  {
    public static int Runs;

    public static async Task SetupOnce()
    {
      Runs++;
      await Task.CompletedTask;
    }

    public static async Task Sibling_Should_BeOmitted()
    {
      Runs++;
      await Task.CompletedTask;
    }

    [Timeout(0)]
    public static async Task ZeroTimeout_Should_NotRun()
    {
      Runs++;
      await Task.CompletedTask;
    }
  }

  public class MethodTagMissRejectionFixture
  {
    public static int Runs;

    public static async Task Sibling_Should_Pass()
    {
      Runs++;
      await Task.CompletedTask;
    }

    [TestTag("A")]
    [Timeout(0)]
    public static async Task ZeroTimeout_Should_NotRun()
    {
      Runs++;
      await Task.CompletedTask;
    }
  }

  public class RegistrationSnapshotOther
  {
    public static int Runs;

    public static async Task OnlyTest()
    {
      Runs++;
      await Task.CompletedTask;
    }
  }
}
