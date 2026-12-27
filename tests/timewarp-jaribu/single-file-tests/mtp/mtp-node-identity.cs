#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:project $(SourceDirectory)timewarp-jaribu-testing-platform/timewarp-jaribu-testing-platform.csproj

#region Purpose
// MTP checks for input-row identity, filter precedence, in-progress publication,
// cleanup text on Failed, Timeout, and Error explanations, and --treenode-filter.
#endregion

#region Design
// MtpSink is exercised in-process through InternalsVisibleTo for run-ci-tests,
// mtp-node-identity, and the multi-file project timewarp-jaribu-tests-mtp.
// Filter and list/run parity go through dotnet test on the validation assembly,
// because those decisions live behind the MTP host. The validation project is
// allowed to fail; assertions read its captured report. The child output is
// not written to the parent log.

// IL3000: single-file hosts report an empty Location, and the check then treats the PDB as absent.
// MTP exit 8 means discovery finished and found nothing.
// The MTP console names failed and skipped tests only. A pass shows up as a summary count.
// One Near-miss sentence names ReturnsTaskOfInt. A forwarding host prints the
// warning, and a host that drops it prints the skipped message. Printing both
// means HostDropsOutputDeviceWarnings misread ProxyOutputDevice.OriginalOutputDevice,
// DotnetTestPassthroughOutputDevice, or IPushOnlyProtocol.IsDisplayMessageForwardingSupported.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace Mtp_
{
  using System.Reflection;
  using System.Text.RegularExpressions;
  using Microsoft.Testing.Platform.Extensions;
  using Microsoft.Testing.Platform.Extensions.Messages;
  using Microsoft.Testing.Platform.Messages;
  using Microsoft.Testing.Platform.TestHost;
  using TimeWarp.Amuru;
  using TimeWarp.Jaribu.TestingPlatform;

  [TestTag("Jaribu")]
  public partial class NodeIdentity_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<NodeIdentity_Given_>();

    public static async Task UnhandledError_Should_UseStableUid()
    {
      string first = JaribuTestFramework.UnhandledErrorUid(new NotSupportedException("same"));
      string second = JaribuTestFramework.UnhandledErrorUid(new NotSupportedException("other"));
      string other = JaribuTestFramework.UnhandledErrorUid(new InvalidOperationException("same"));
      first.ShouldBe("Jaribu.Error.System.NotSupportedException");
      second.ShouldBe(first);
      other.ShouldBe("Jaribu.Error.System.InvalidOperationException");
      first.Contains('-').ShouldBeFalse();
      await Task.CompletedTask;
    }

    [Proves(typeof(TestNodeInfo), nameof(TestNodeInfo.DisplayName))]
    public static async Task StartedFailure_Should_PublishInProgressAndParameters()
    {
      MethodInfo methodInfo = typeof(Probe).GetMethod(nameof(Probe.Sample))!;
      methodInfo.ShouldNotBeNull();

      RecordingBus recordingBus = new();
      MtpSink mtpSink = new(new FakeProducer(), recordingBus, new SessionUid("session"));
      TestNodeInfo testNodeInfo = new(
        "Probe.Sample[0]",
        "Sample(fail)",
        TestNodeState.Failed,
        Message: "boom",
        Parameters: new object?[] { "fail" },
        Method: methodInfo);

      await mtpSink.OnTestStartedAsync(testNodeInfo);
      await mtpSink.OnTestCompletedAsync(testNodeInfo);

      recordingBus.Messages.Count.ShouldBe(2);

      TestNode startedTestNode = recordingBus.Messages[0].TestNode;
      startedTestNode.Uid.Value.ShouldBe("Probe.Sample[0]");
      startedTestNode.Properties.Single<TestNodeStateProperty>().ShouldBeOfType<InProgressTestNodeStateProperty>();
      TestMethodIdentifierProperty testMethodIdentifierProperty = startedTestNode.Properties.Single<TestMethodIdentifierProperty>();
      testMethodIdentifierProperty.MethodName.ShouldBe(nameof(Probe.Sample));
      testMethodIdentifierProperty.ParameterTypeFullNames.ShouldBe(["System.String"]);
      testMethodIdentifierProperty.Namespace.ShouldBe("Mtp_");
      testMethodIdentifierProperty.TypeName.ShouldBe("NodeIdentity_Given_+Probe");
      TestMetadataProperty testMetadataProperty = startedTestNode.Properties.OfType<TestMetadataProperty>().Single();
      testMetadataProperty.Key.ShouldBe("jaribu.parameter.0");
      testMetadataProperty.Value.ShouldBe("fail");

      TestNode completedTestNode = recordingBus.Messages[1].TestNode;
      completedTestNode.Properties.Single<TestNodeStateProperty>().ShouldBeOfType<FailedTestNodeStateProperty>();
      completedTestNode.Properties.OfType<TestMetadataProperty>().Single().Value.ShouldBe("fail");

      TestFileLocationProperty? testFileLocationProperty = startedTestNode.Properties.SingleOrDefault<TestFileLocationProperty>();
#pragma warning disable IL3000
      string? assemblyPath = methodInfo.Module.Assembly.Location;
#pragma warning restore IL3000
      bool pdbExists = !string.IsNullOrEmpty(assemblyPath) &&
        File.Exists(Path.ChangeExtension(assemblyPath, ".pdb"));
      if (pdbExists)
      {
        TestFileLocationProperty presentTestFileLocationProperty = testFileLocationProperty.ShouldNotBeNull();
        presentTestFileLocationProperty.FilePath.ShouldContain("mtp-node-identity.cs");
      }
    }

    [Proves(typeof(TestNodeInfo), nameof(TestNodeInfo.DisplayName))]
    public static async Task CleanupMessage_Should_ReachFailedTimeoutAndErrorExplanations()
    {
      RecordingBus recordingBus = new();
      MtpSink mtpSink = new(new FakeProducer(), recordingBus, new SessionUid("session"));
      ArgumentException argumentException = new("body boom");
      const string FailedMessage = "body boom; CleanUp InvalidOperationException: cleanup boom";
      const string TimeoutMessage = "Timeout after 1ms; CleanUp InvalidOperationException: cleanup boom";
      const string ErrorMessage =
        "InvalidOperationException: body boom; CleanUp InvalidOperationException: cleanup boom";

      await mtpSink.OnTestCompletedAsync(new TestNodeInfo(
        "Probe.Failed",
        "Failed",
        TestNodeState.Failed,
        Exception: argumentException,
        Message: FailedMessage));
      await mtpSink.OnTestCompletedAsync(new TestNodeInfo(
        "Probe.Timeout",
        "Timeout",
        TestNodeState.Timeout,
        Exception: new TimeoutException("timed out"),
        Message: TimeoutMessage));
      await mtpSink.OnTestCompletedAsync(new TestNodeInfo(
        "Probe.Error",
        "Error",
        TestNodeState.Error,
        Exception: new InvalidOperationException("body boom"),
        Message: ErrorMessage));

      recordingBus.Messages.Count.ShouldBe(3);

      FailedTestNodeStateProperty failedTestNodeStateProperty = recordingBus.Messages[0].TestNode.Properties
        .Single<TestNodeStateProperty>()
        .ShouldBeOfType<FailedTestNodeStateProperty>();
      failedTestNodeStateProperty.Exception.ShouldBeSameAs(argumentException);
      failedTestNodeStateProperty.Explanation.ShouldBe(FailedMessage);

      TimeoutTestNodeStateProperty timeoutTestNodeStateProperty = recordingBus.Messages[1].TestNode.Properties
        .Single<TestNodeStateProperty>()
        .ShouldBeOfType<TimeoutTestNodeStateProperty>();
      timeoutTestNodeStateProperty.Explanation.ShouldBe(TimeoutMessage);
      timeoutTestNodeStateProperty.Exception.ShouldBeOfType<TimeoutException>();

      ErrorTestNodeStateProperty errorTestNodeStateProperty = recordingBus.Messages[2].TestNode.Properties
        .Single<TestNodeStateProperty>()
        .ShouldBeOfType<ErrorTestNodeStateProperty>();
      errorTestNodeStateProperty.Explanation.ShouldBe(ErrorMessage);
      Exception errorException = errorTestNodeStateProperty.Exception.ShouldNotBeNull();
      errorException.Message.ShouldBe("body boom");
    }

    [Proves(typeof(TestNodeInfo), nameof(TestNodeInfo.DisplayName))]
    public static async Task Cancelled_Should_MapToCancelledStateProperty()
    {
      RecordingBus recordingBus = new();
      MtpSink mtpSink = new(new FakeProducer(), recordingBus, new SessionUid("session"));
      OperationCanceledException operationCanceledException = new("stopped");
      await mtpSink.OnTestCompletedAsync(new TestNodeInfo(
        "Probe.Cancelled",
        "Cancelled",
        TestNodeState.Cancelled,
        Exception: operationCanceledException,
        Message: "stopped"));

      recordingBus.Messages.Count.ShouldBe(1);
#pragma warning disable MTP0001 // MTP 2.3.3 still exposes this property. The sink maps Cancelled to it.
      CancelledTestNodeStateProperty cancelledTestNodeStateProperty = recordingBus.Messages[0].TestNode.Properties
        .Single<TestNodeStateProperty>()
        .ShouldBeOfType<CancelledTestNodeStateProperty>();
#pragma warning restore MTP0001
      cancelledTestNodeStateProperty.Explanation.ShouldBe("stopped");
      cancelledTestNodeStateProperty.Exception.ShouldBeSameAs(operationCanceledException);
    }

    public static async Task FilterClass_Should_OmitOtherClasses()
    {
      CommandOutput basicCommandOutput = await RunValidationAsync("--list-tests", "--", "--filter-class", "Basic");
      string basicText = Normalize(basicCommandOutput.Combined);
      basicCommandOutput.ExitCode.ShouldBe(0, basicText);
      basicText.ShouldContain("PassingTest");
      basicText.ShouldNotContain("NullReferenceExceptionTest");
      basicText.ShouldNotContain("SetupWasCalledTest");

      CommandOutput noneCommandOutput = await RunValidationAsync("--list-tests", "--", "--filter-class", "NoSuchClass036001");
      string noneText = Normalize(noneCommandOutput.Combined);
      noneCommandOutput.ExitCode.ShouldBe(8, noneText);
      DiscoveredCount(noneText).ShouldBe(0);
      noneText.ShouldNotContain("PassingTest");
    }

    public static async Task FilterTagCli_Should_WinOverEnvironment()
    {
      CommandOutput environmentOnlyCommandOutput = await RunValidationAsync(
        ["--", "--filter-class", "Tests"],
        ("JARIBU_FILTER_TAG", "EdgeCases"));
      string environmentText = Normalize(environmentOnlyCommandOutput.Combined);
      environmentText.ShouldContain("skipped PassingTest");
      environmentText.ShouldContain("No matching tag 'EdgeCases'");
      environmentText.ShouldContain("failed NullReferenceExceptionTest");

      CommandOutput cliWinsCommandOutput = await RunValidationAsync(
        ["--", "--filter-class", "Basic", "--filter-method", "TimeoutNotExceededTest", "--filter-tag", "MtpValidation"],
        ("JARIBU_FILTER_TAG", "EdgeCases"));
      string cliText = Normalize(cliWinsCommandOutput.Combined);
      SummaryCount(cliText, "total").ShouldBe(1);
      SummaryCount(cliText, "succeeded").ShouldBe(1);
      SummaryCount(cliText, "failed").ShouldBe(0);
      SummaryCount(cliText, "skipped").ShouldBe(0);
      cliText.ShouldNotContain("No matching tag");

      CommandOutput cliSkipsOtherClassCommandOutput = await RunValidationAsync(
        ["--", "--filter-class", "EdgeCase", "--filter-tag", "MtpValidation"],
        ("JARIBU_FILTER_TAG", "EdgeCases"));
      string skippedClassText = Normalize(cliSkipsOtherClassCommandOutput.Combined);
      skippedClassText.ShouldContain("skipped NullReferenceExceptionTest");
      skippedClassText.ShouldContain("No matching tag 'MtpValidation'");
      skippedClassText.ShouldNotContain("failed NullReferenceExceptionTest");

      CommandOutput blankCommandOutput = await RunValidationAsync(
        ["--", "--filter-class", "Basic", "--filter-method", "TimeoutNotExceededTest"],
        ("JARIBU_FILTER_TAG", "   "));
      string blankText = Normalize(blankCommandOutput.Combined);
      SummaryCount(blankText, "total").ShouldBe(1);
      SummaryCount(blankText, "succeeded").ShouldBe(1);
      SummaryCount(blankText, "skipped").ShouldBe(0);
      blankText.ShouldNotContain("No matching tag");
    }

    public static async Task InputRows_Should_ListAndRunTheSameNodes()
    {
      CommandOutput listedCommandOutput = await RunValidationAsync("--list-tests", "--", "--filter-class", "InputIdentity");
      string listedText = Normalize(listedCommandOutput.Combined);
      listedCommandOutput.ExitCode.ShouldBe(0, listedText);
      DiscoveredCount(listedText).ShouldBe(2);
      listedText.ShouldContain("FailThenPass(\"fail\")");
      listedText.ShouldContain("FailThenPass(\"pass\")");

      CommandOutput ranCommandOutput = await RunValidationAsync("--", "--filter-class", "InputIdentity");
      string ranText = Normalize(ranCommandOutput.Combined);
      ranText.ShouldContain("failed FailThenPass(\"fail\")");
      SummaryCount(ranText, "total").ShouldBe(2);
      SummaryCount(ranText, "failed").ShouldBe(1);
      SummaryCount(ranText, "succeeded").ShouldBe(1);
    }

    public static async Task TreeNodeFilter_Should_SelectTheRequestedSet()
    {
      const string PassingPath =
        "/timewarp-jaribu-mtp-validation/TimeWarp.Jaribu.MtpValidation/BasicTests/PassingTest";
      const string InputPath =
        "/timewarp-jaribu-mtp-validation/TimeWarp.Jaribu.MtpValidation/InputIdentityTests/FailThenPass";

      CommandOutput oneMethodCommandOutput = await RunValidationAsync("--list-tests", "--", "--treenode-filter", PassingPath);
      string oneMethodText = Normalize(oneMethodCommandOutput.Combined);
      oneMethodCommandOutput.ExitCode.ShouldBe(0, oneMethodText);
      DiscoveredCount(oneMethodText).ShouldBe(1);
      oneMethodText.ShouldContain("PassingTest");
      oneMethodText.ShouldNotContain("AssertionPassingTest");
      oneMethodText.ShouldNotContain("NullReferenceExceptionTest");
      oneMethodText.ShouldNotContain("FailThenPass");

      CommandOutput bothRowsCommandOutput = await RunValidationAsync("--list-tests", "--", "--treenode-filter", InputPath);
      string bothRowsText = Normalize(bothRowsCommandOutput.Combined);
      bothRowsCommandOutput.ExitCode.ShouldBe(0, bothRowsText);
      DiscoveredCount(bothRowsText).ShouldBe(2);
      bothRowsText.ShouldContain("FailThenPass(\"fail\")");
      bothRowsText.ShouldContain("FailThenPass(\"pass\")");
      bothRowsText.ShouldNotContain("PassingTest");

      CommandOutput taggedCommandOutput = await RunValidationAsync(
        "--list-tests",
        "--",
        "--treenode-filter",
        "/**[TestTag=EdgeCases]");
      string taggedText = Normalize(taggedCommandOutput.Combined);
      taggedCommandOutput.ExitCode.ShouldBe(0, taggedText);
      DiscoveredCount(taggedText).ShouldBe(5);
      taggedText.ShouldContain("NullReferenceExceptionTest");
      taggedText.ShouldContain("ArgumentExceptionTest");
      taggedText.ShouldNotContain("PassingTest");
      taggedText.ShouldNotContain("FailThenPass");

      CommandOutput oneRowCommandOutput = await RunValidationAsync(
        "--list-tests",
        "--",
        "--treenode-filter",
        "/**[jaribu.parameter.0=fail]");
      string oneRowText = Normalize(oneRowCommandOutput.Combined);
      oneRowCommandOutput.ExitCode.ShouldBe(0, oneRowText);
      DiscoveredCount(oneRowText).ShouldBe(1);
      oneRowText.ShouldContain("FailThenPass(\"fail\")");
      oneRowText.ShouldNotContain("FailThenPass(\"pass\")");

      CommandOutput noneCommandOutput = await RunValidationAsync(
        "--list-tests",
        "--",
        "--treenode-filter",
        "/timewarp-jaribu-mtp-validation/TimeWarp.Jaribu.MtpValidation/BasicTests/NoSuchMethod");
      string noneText = Normalize(noneCommandOutput.Combined);
      noneCommandOutput.ExitCode.ShouldBe(8, noneText);
      DiscoveredCount(noneText).ShouldBe(0);

      CommandOutput ranCommandOutput = await RunValidationAsync("--", "--treenode-filter", PassingPath);
      string ranText = Normalize(ranCommandOutput.Combined);
      ranCommandOutput.ExitCode.ShouldBe(0, ranText);
      ranText.ShouldNotContain("AssertionPassingTest");
      ranText.ShouldNotContain("FailThenPass");
      SummaryCount(ranText, "total").ShouldBe(1);
      SummaryCount(ranText, "succeeded").ShouldBe(1);
      SummaryCount(ranText, "failed").ShouldBe(0);
    }

    public static async Task SignatureWarnings_Should_ShowAndHonorMtpFlags()
    {
      CommandOutput warnedCommandOutput = await RunValidationAsync("--", "--filter-class", "SignatureWarning");
      string warnedText = Normalize(warnedCommandOutput.Combined);
      warnedCommandOutput.ExitCode.ShouldBe(0, warnedText);
      warnedText.ShouldContain("Near-miss");
      warnedText.ShouldContain("ReturnsTaskOfInt");
      int nearMissSentences = Regex.Count
      (
        warnedText,
        "Near-miss test '[^']*ReturnsTaskOfInt'"
      );
      nearMissSentences.ShouldBe(1, warnedText);
      SummaryCount(warnedText, "skipped").ShouldBeLessThanOrEqualTo(1);
      SummaryCount(warnedText, "succeeded").ShouldBe(1);
      SummaryCount(warnedText, "failed").ShouldBe(0);

      CommandOutput strictCommandOutput = await RunValidationAsync(
        "--",
        "--filter-class",
        "SignatureWarning",
        "--strict-signatures");
      string strictText = Normalize(strictCommandOutput.Combined);
      strictCommandOutput.ExitCode.ShouldNotBe(0, strictText);
      strictText.ShouldContain("ReturnsTaskOfInt");
      SummaryCount(strictText, "failed").ShouldBeGreaterThan(0);
      SummaryCount(strictText, "skipped").ShouldBe(0);

      CommandOutput emptyCommandOutput = await RunValidationAsync("--", "--filter-class", "AllowEmptyProbe");
      string emptyText = Normalize(emptyCommandOutput.Combined);
      emptyCommandOutput.ExitCode.ShouldNotBe(0, emptyText);
      emptyText.ShouldContain("No tests executed. Set TestRunOptions.AllowEmpty");
      emptyText.ShouldContain("--allow-empty");

      CommandOutput allowedCommandOutput = await RunValidationAsync(
        "--",
        "--filter-class",
        "AllowEmptyProbe",
        "--allow-empty");
      string allowedText = Normalize(allowedCommandOutput.Combined);
      allowedText.ShouldNotContain("No tests executed");
      allowedCommandOutput.ExitCode.ShouldNotBe(2, allowedText);

      const string PassingPath =
        "/timewarp-jaribu-mtp-validation/TimeWarp.Jaribu.MtpValidation/BasicTests/PassingTest";
      CommandOutput selectedCommandOutput = await RunValidationAsync("--", "--treenode-filter", PassingPath);
      string selectedText = Normalize(selectedCommandOutput.Combined);
      selectedCommandOutput.ExitCode.ShouldBe(0, selectedText);
      selectedText.ShouldNotContain("No tests executed");
      selectedText.ShouldNotContain("AllowEmptyProbe");
      selectedText.ShouldNotContain("ReturnsTaskOfInt");
      SummaryCount(selectedText, "total").ShouldBe(1);

      CommandOutput strictSelectedCommandOutput = await RunValidationAsync(
        "--",
        "--treenode-filter",
        PassingPath,
        "--strict-signatures");
      string strictSelectedText = Normalize(strictSelectedCommandOutput.Combined);
      strictSelectedCommandOutput.ExitCode.ShouldBe(0, strictSelectedText);
      strictSelectedText.ShouldNotContain("ReturnsTaskOfInt");
      strictSelectedText.ShouldNotContain("No tests executed");
      SummaryCount(strictSelectedText, "total").ShouldBe(1);
      SummaryCount(strictSelectedText, "failed").ShouldBe(0);
      SummaryCount(strictSelectedText, "succeeded").ShouldBe(1);
    }

    private static string Normalize(string output)
    {
      string withoutCarriageReturns = output.Replace("\r", "", StringComparison.Ordinal);
      return AnsiEscape().Replace(withoutCarriageReturns, "");
    }

    [GeneratedRegex(@"\x1b\[[0-9;]*m", RegexOptions.CultureInvariant)]
    private static partial Regex AnsiEscape();

    private static int DiscoveredCount(string output)
    {
      Match match = Regex.Match(output, @"^Discovered (\d+) tests\.$", RegexOptions.Multiline);
      match.Success.ShouldBeTrue(output);
      return int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
    }

    private static int SummaryCount(string output, string label)
    {
      Match match = Regex.Match(output, $@"^\s*{label}: (\d+)\s*$", RegexOptions.Multiline);
      match.Success.ShouldBeTrue(output);
      return int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
    }

    private static Task<CommandOutput> RunValidationAsync(params string[] arguments)
    {
      return RunValidationAsync(arguments, environment: null);
    }

    private static Task<CommandOutput> RunValidationAsync(
      string[] arguments,
      (string Name, string Value)? environment)
    {
      string root = FindRepoRoot();
      string project = Path.Combine(
        root,
        "tests",
        "timewarp-jaribu-mtp-validation",
        "timewarp-jaribu-mtp-validation.csproj");

      DotNetTestBuilder dotNetTestBuilder = DotNet.Test()
        .WithProject(project)
        .WithNoLogo()
        .WithArguments(arguments)
        .WithWorkingDirectory(root)
        .WithNoValidation();

      if (environment is (string name, string value))
      {
        dotNetTestBuilder = dotNetTestBuilder.WithEnvironmentVariable(name, value);
      }

      return dotNetTestBuilder.CaptureAsync();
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

    private sealed class Probe
    {
      public static async Task Sample(string value)
      {
        _ = value;
        await Task.CompletedTask;
      }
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
      public string Uid => "mtp-node-identity";

      public string Version => "1";

      public string DisplayName => "mtp-node-identity";

      public string Description => "records MTP messages";

      public Type[] DataTypesProduced => [typeof(TestNodeUpdateMessage)];

      public Task<bool> IsEnabledAsync() => Task.FromResult(true);
    }
  }
}
