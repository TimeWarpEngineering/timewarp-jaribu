#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:project $(SourceDirectory)timewarp-jaribu-testing-platform/timewarp-jaribu-testing-platform.csproj
#:include ../../../../tools/dev-cli/endpoints/release-gate.cs

#region Purpose
// MTP checks for sequence parameter text, missing-exception messages, real timing, PDB misses, and extension identity.
#endregion

#region Design
// MtpSink, MethodSourceLocation, JaribuTestFramework, and the two extensions are internal.
// The adapter project's conditional InternalsVisibleTo entries grant access to this runfile and the other test assemblies.
// Timing is asserted from the timestamps on the node. A duration with no timestamps publishes none.
// An unsupported request publishes one Error node and returns. A bus that throws makes
// an AggregateException that keeps the original exception and the publish failure.
// On a host that cannot emit a DynamicMethod, the PDB case is a smoke check of an ordinary method.

// IL3000: a single-file host reports an empty Location. This reads the library the process loaded.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace Mtp_
{
  using System.IO.Compression;
  using System.Reflection;
  using System.Runtime.Versioning;
  using System.Reflection.Emit;
  using System.Runtime.CompilerServices;
  using DevCli.Commands;
  using Microsoft.Testing.Platform.Extensions;
  using Microsoft.Testing.Platform.Extensions.Messages;
  using Microsoft.Testing.Platform.Extensions.TestFramework;
  using Microsoft.Testing.Platform.Messages;
  using Microsoft.Testing.Platform.Requests;
  using Microsoft.Testing.Platform.TestHost;
  using TimeWarp.Jaribu.TestingPlatform;

  [TestTag("Jaribu")]
  public class ReviewCleanups_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<ReviewCleanups_Given_>();

    public static async Task FormatParameter_Should_PrintSequenceElementsAndLeaveStringsUnquoted()
    {
      List<int> numbers = [1, 2];
      List<string> words = ["a", "b"];
      MtpNodeMetadata.FormatParameter(numbers).ShouldBe("[1,2]");
      MtpNodeMetadata.FormatParameter(words).ShouldBe("[a,b]");
      MtpNodeMetadata.FormatParameter("fail").ShouldBe("fail");
      MtpNodeMetadata.FormatParameter(null).ShouldBe("null");
      await Task.CompletedTask;
    }

    [Proves(typeof(TestNodeInfo), nameof(TestNodeInfo.DisplayName))]
    public static async Task MissingException_Should_SayTheCoreSuppliedNone()
    {
      await AssertMissingAsync(TestNodeState.Failed);
      await AssertMissingAsync(TestNodeState.Timeout);
      await AssertMissingAsync(TestNodeState.Error);
    }

    [Proves(typeof(TestNodeInfo), nameof(TestNodeInfo.DisplayName))]
    public static async Task Timing_Should_UseNodeTimestamps()
    {
      DateTimeOffset start = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
      DateTimeOffset end = start.AddMilliseconds(12);
      RecordingBus recordingBus = new();
      MtpSink mtpSink = new(new FakeProducer(), recordingBus, new SessionUid("session"));

      await mtpSink.OnTestCompletedAsync(new TestNodeInfo(
        "Probe.Timed",
        "Timed",
        TestNodeState.Passed,
        Duration: TimeSpan.FromMilliseconds(12),
        StartTime: start,
        EndTime: end));

      TimingInfo timingInfo = recordingBus.Messages.Single().TestNode.Properties.Single<TimingProperty>().GlobalTiming;
      timingInfo.StartTime.ShouldBe(start);
      timingInfo.EndTime.ShouldBe(end);
      timingInfo.Duration.ShouldBe(TimeSpan.FromMilliseconds(12));
    }

    [Proves(typeof(TestNodeInfo), nameof(TestNodeInfo.DisplayName))]
    public static async Task DurationWithoutTimestamps_Should_PublishNoTiming()
    {
      RecordingBus recordingBus = new();
      MtpSink mtpSink = new(new FakeProducer(), recordingBus, new SessionUid("session"));

      await mtpSink.OnTestCompletedAsync(new TestNodeInfo(
        "Probe.DurationOnly",
        "DurationOnly",
        TestNodeState.Passed,
        Duration: TimeSpan.FromMilliseconds(12)));

      recordingBus.Messages.Single().TestNode.Properties.OfType<TimingProperty>().ShouldBeEmpty();
    }

    public static async Task PdbLookup_Should_MissADynamicMethod_SmokeCheckWhenDynamicCodeIsUnsupported()
    {
      if (!RuntimeFeature.IsDynamicCodeSupported)
      {
        MethodInfo methodInfo = typeof(ReviewCleanups_Given_).GetMethod(
          nameof(PdbLookup_Should_MissADynamicMethod_SmokeCheckWhenDynamicCodeIsUnsupported))!;
        Should.NotThrow(() => MethodSourceLocation.TryCreate(methodInfo));
        await Task.CompletedTask;
        return;
      }

      DynamicMethod dynamicMethod = new("DynamicProbe", typeof(void), Type.EmptyTypes);
      MethodSourceLocation.TryCreate(dynamicMethod).ShouldBeNull();
      MethodSourceLocation.Clear();
      MethodSourceLocation.TryCreate(dynamicMethod).ShouldBeNull();
      await Task.CompletedTask;
    }

    public static async Task PdbLookup_Should_ResolveAgainAfterTheCacheIsCleared()
    {
      MethodSourceLocation.Clear();
      MethodInfo methodInfo = typeof(ReviewCleanups_Given_).GetMethod(
        nameof(PdbLookup_Should_ResolveAgainAfterTheCacheIsCleared))!;
      TestFileLocationProperty? firstTestFileLocationProperty = MethodSourceLocation.TryCreate(methodInfo);
      TestFileLocationProperty? secondTestFileLocationProperty = MethodSourceLocation.TryCreate(methodInfo);
      MethodSourceLocation.Clear();
      TestFileLocationProperty? thirdTestFileLocationProperty = MethodSourceLocation.TryCreate(methodInfo);
      if (firstTestFileLocationProperty is null)
      {
        secondTestFileLocationProperty.ShouldBeNull();
        thirdTestFileLocationProperty.ShouldBeNull();
      }
      else
      {
        TestFileLocationProperty cachedTestFileLocationProperty = secondTestFileLocationProperty.ShouldNotBeNull();
        TestFileLocationProperty rereadTestFileLocationProperty = thirdTestFileLocationProperty.ShouldNotBeNull();
        cachedTestFileLocationProperty.FilePath.ShouldBe(firstTestFileLocationProperty.FilePath);
        rereadTestFileLocationProperty.FilePath.ShouldBe(firstTestFileLocationProperty.FilePath);
        cachedTestFileLocationProperty.LineSpan.ShouldBe(firstTestFileLocationProperty.LineSpan);
        rereadTestFileLocationProperty.LineSpan.ShouldBe(firstTestFileLocationProperty.LineSpan);
      }

      await Task.CompletedTask;
    }

    public static async Task UnsupportedRequest_Should_PublishAnErrorAndReturn()
    {
      RecordingBus recordingBus = new();
      CompletionNotifier completionNotifier = new();
      await using JaribuTestFramework jaribuTestFramework = new(new JaribuExtension(), new UnusedServices());

      await jaribuTestFramework.ExecuteRequestAsync(UnsupportedContext(recordingBus, completionNotifier));

      completionNotifier.Completed.ShouldBeTrue();
      TestNode testNode = recordingBus.Messages.Single().TestNode;
      Exception exception = ExceptionOf(testNode, TestNodeState.Error);
      exception.ShouldBeOfType<NotSupportedException>();
      exception.Message.ShouldContain("Unsupported MTP request type");
    }

    public static async Task UnsupportedRequest_Should_AggregateAFailedPublishWithTheOriginal()
    {
      CompletionNotifier completionNotifier = new();
      await using JaribuTestFramework jaribuTestFramework = new(new JaribuExtension(), new UnusedServices());
      InvalidOperationException invalidOperationException = new("publish failed");

      AggregateException aggregateException = await Should.ThrowAsync<AggregateException>(
        async () => await jaribuTestFramework.ExecuteRequestAsync(UnsupportedContext(new ThrowingBus(invalidOperationException), completionNotifier)));

      completionNotifier.Completed.ShouldBeTrue();
      aggregateException.Message.ShouldContain("could not publish the unhandled-exception node");
      aggregateException.InnerExceptions.Count.ShouldBe(2);
      aggregateException.InnerExceptions[0].ShouldBeOfType<NotSupportedException>();
      aggregateException.InnerExceptions[1].ShouldBeSameAs(invalidOperationException);
    }

    public static async Task Extensions_Should_UseDistinctUidsAndInformationalVersion()
    {
      JaribuExtension jaribuExtension = new();
      JaribuCommandLineOptionsProvider jaribuCommandLineOptionsProvider = new();
      jaribuExtension.Uid.ShouldBe("TimeWarp.Jaribu");
      jaribuCommandLineOptionsProvider.Uid.ShouldBe("TimeWarp.Jaribu.CommandLine");
      jaribuExtension.Version.ShouldBe(jaribuCommandLineOptionsProvider.Version);

      string? informational = typeof(JaribuExtension).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
        ?.InformationalVersion;
      string expected = informational ?? string.Empty;
      int plus = expected.IndexOf('+', StringComparison.Ordinal);
      if (plus > 0)
      {
        expected = expected[..plus];
      }

      jaribuExtension.Version.ShouldBe(expected);
      await Task.CompletedTask;
    }

    public static Task PackedTestingPlatform_Should_StillGrantTestInternalsUntilTheReleasePack()
    {
#pragma warning disable IL3000
      string granted = typeof(JaribuExtension).Assembly.Location;
#pragma warning restore IL3000
      File.Exists(granted).ShouldBeTrue();
      IReadOnlyList<string> friends = ReleaseGate.ReadInternalsVisibleTo(granted);
      friends.ShouldContain("mtp-review-cleanups");
      friends.ShouldContain("run-ci-tests");
      friends.ShouldContain("timewarp-jaribu-tests-mtp");
      InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(
        () => ReleaseGate.RequireNoInternalsVisibleTo(granted));
      invalidOperationException.Message.ShouldContain("mtp-review-cleanups");

      string root = Directory.CreateTempSubdirectory("jaribu-ivt-granted-").FullName;
      try
      {
        string packagePath = Path.Combine(root, "TimeWarp.Jaribu.TestingPlatform.0.0.0.nupkg");
        WriteLibPackage(
          packagePath,
          $"lib/{TargetFrameworkMoniker()}/TimeWarp.Jaribu.TestingPlatform.dll",
          granted);
        InvalidOperationException packedInvalidOperationException = Should.Throw<InvalidOperationException>(
          () => ReleaseGate.RequirePackageGrantsNoInternals(packagePath));
        packedInvalidOperationException.Message.ShouldContain("mtp-review-cleanups");
      }
      finally
      {
        Directory.Delete(root, recursive: true);
      }

      return Task.CompletedTask;
    }

    private static async Task AssertMissingAsync(TestNodeState testNodeState)
    {
      RecordingBus recordingBus = new();
      MtpSink mtpSink = new(new FakeProducer(), recordingBus, new SessionUid("session"));
      await mtpSink.OnTestCompletedAsync(new TestNodeInfo(
        $"Probe.{testNodeState}",
        testNodeState.ToString(),
        testNodeState,
        Message: "detail"));

      Exception exception = ExceptionOf(recordingBus.Messages.Single().TestNode, testNodeState);
      exception.ShouldBeOfType<InvalidOperationException>();
      exception.Message.ShouldContain("supplied no exception");
      exception.Message.ShouldContain("detail");
      exception.ShouldNotBeOfType<TimeoutException>();
    }

    private static Exception ExceptionOf(TestNode testNode, TestNodeState testNodeState)
    {
      TestNodeStateProperty testNodeStateProperty = testNode.Properties.Single<TestNodeStateProperty>();
      return testNodeState switch
      {
        TestNodeState.Failed => testNodeStateProperty.ShouldBeOfType<FailedTestNodeStateProperty>().Exception!,
        TestNodeState.Timeout => testNodeStateProperty.ShouldBeOfType<TimeoutTestNodeStateProperty>().Exception!,
        TestNodeState.Error => testNodeStateProperty.ShouldBeOfType<ErrorTestNodeStateProperty>().Exception!,
        _ => throw new InvalidOperationException($"Unexpected state {testNodeState}.")
      };
    }

#pragma warning disable TPEXP // ExecuteRequestContext is the MTP host boundary this test drives
    private static ExecuteRequestContext UnsupportedContext(IMessageBus messageBus, CompletionNotifier completionNotifier)
    {
      ConstructorInfo constructorInfo = typeof(TestSessionContext).GetConstructor(
        BindingFlags.Instance | BindingFlags.NonPublic,
        binder: null,
        [typeof(SessionUid)],
        modifiers: null)
        ?? throw new InvalidOperationException("TestSessionContext constructor was not found.");
      TestSessionContext testSessionContext = (TestSessionContext)constructorInfo.Invoke([new SessionUid("unhandled")]);
      return new ExecuteRequestContext(new UnsupportedRequest(testSessionContext), messageBus, completionNotifier, CancellationToken.None);
    }
#pragma warning restore TPEXP

    private static void WriteLibPackage(string packagePath, string entryName, string assemblyPath)
    {
      using FileStream currentFileStream = File.Create(packagePath);
      using ZipArchive zipArchive = new(currentFileStream, ZipArchiveMode.Create);
      ZipArchiveEntry zipArchiveEntry = zipArchive.CreateEntry(entryName);
      using Stream entryStream = zipArchiveEntry.Open();
      using FileStream assemblyFileStream = File.OpenRead(assemblyPath);
      assemblyFileStream.CopyTo(entryStream);
    }

    private sealed class UnsupportedRequest(TestSessionContext testSessionContext) : IRequest
    {
      public TestSessionContext Session { get; } = testSessionContext;
    }

#pragma warning disable TPEXP // The completion notifier is the MTP host signal ExecuteRequestAsync calls
    private sealed class CompletionNotifier : IExecuteRequestCompletionNotifier
    {
      public bool Completed { get; private set; }

      public void Complete() => Completed = true;
    }
#pragma warning restore TPEXP

    private sealed class UnusedServices : IServiceProvider
    {
      public object? GetService(Type serviceType) => null;
    }

    private sealed class ThrowingBus(Exception publishFailureException) : IMessageBus
    {
      public Task PublishAsync(IDataProducer dataProducer, IData data) => throw publishFailureException;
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
      public string Uid => "mtp-review-cleanups";

      public string Version => "1";

      public string DisplayName => "mtp-review-cleanups";

      public string Description => "records MTP messages";

      public Type[] DataTypesProduced => [typeof(TestNodeUpdateMessage)];

      public Task<bool> IsEnabledAsync() => Task.FromResult(true);
    }

    private static string TargetFrameworkMoniker()
    {
      TargetFrameworkAttribute targetFrameworkAttribute =
        Assembly.GetExecutingAssembly().GetCustomAttribute<TargetFrameworkAttribute>()
        ?? throw new InvalidOperationException("The test assembly declares no target framework.");

      const string VersionMarker = ",Version=v";
      int marker = targetFrameworkAttribute.FrameworkName.IndexOf(VersionMarker, StringComparison.Ordinal);
      if (marker < 0 || marker + VersionMarker.Length >= targetFrameworkAttribute.FrameworkName.Length)
      {
        throw new InvalidOperationException(
          $"Cannot read a TFM from '{targetFrameworkAttribute.FrameworkName}'.");
      }

      return "net" + targetFrameworkAttribute.FrameworkName[(marker + VersionMarker.Length)..];
    }
  }
}
