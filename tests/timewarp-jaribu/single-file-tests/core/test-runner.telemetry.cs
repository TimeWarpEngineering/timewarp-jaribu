#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:include test-runner.telemetry.fixtures.cs

#region Purpose
// Proves per-test span shape, outcome mapping, TRACEPARENT parenting, and OTLP flush.
#endregion

#region Design
// Fixtures are not registered. Telemetry_Given_ drives them through RunTestsAsync
// under an ActivityListener. The export case launches telemetry-export-probe.cs
// so the provider sees the endpoint at process start. The quiet half leaves the
// base endpoint blank and points OTEL_EXPORTER_OTLP_TRACES_ENDPOINT at its listener.
// Clearing Activity.Current for the TRACEPARENT case keeps the outer test span
// from becoming the parent. The listener is disposed before this method returns,
// so the outer span is not in the capture.
// Fixtures and the capture types live in a sibling file so this file stays
// within the line cap. A single-file run includes that sibling.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  using TimeWarp.Amuru;

  [TestTag("Jaribu")]
  public class Telemetry_Given_
  {
    private const string TraceId = "07107107107107107107107107107107";
    private const string ParentSpanId = "b071b071b071b071";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Telemetry_Given_>();

    [TestTag("omit")]
    private sealed class FilteredSpanFixture
    {
      public static Task First() => Task.CompletedTask;
      public static Task Second() => Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task FilteredMethods_Should_OnlyContributeToClassCount()
    {
      using TelemetryCapture telemetryCapture = new();
      await TestRunner.RunTestsAsync<FilteredSpanFixture>(
        NullSink.Instance, new TestRunOptions { ExcludeTags = ["omit"] });

      string className = typeof(FilteredSpanFixture).FullName!;
      telemetryCapture.TestsFor(className).ShouldBeEmpty();
      CapturedSpan classCapturedSpan = telemetryCapture.ForClass(className).Single();
      classCapturedSpan.Tags[JaribuTelemetry.FilteredCountAttribute].ShouldBe("2");
      classCapturedSpan.Tags[JaribuTelemetry.SkippedCountAttribute].ShouldBe("0");
      classCapturedSpan.Tags[JaribuTelemetry.OutcomeAttribute].ShouldBe(JaribuTelemetry.OutcomeSkipped);
      classCapturedSpan.activityStatusCode.ShouldBe(ActivityStatusCode.Unset);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Cases_Should_EmitClassMethodAndHookSpans()
    {
      using TelemetryCapture telemetryCapture = new();
      await TestRunner.RunTestsAsync<TelemetrySpanFixture>(NullSink.Instance);

      string className = typeof(TelemetrySpanFixture).FullName!;
      CapturedSpan classSpanCapturedSpan = telemetryCapture.ForClass(className).Single(capturedSpan =>
        capturedSpan.Name.StartsWith(JaribuTelemetry.ClassSpanPrefix, StringComparison.Ordinal));
      classSpanCapturedSpan.Tags[JaribuTelemetry.ClassAttribute].ShouldBe(className);
      classSpanCapturedSpan.Tags[JaribuTelemetry.OutcomeAttribute].ShouldBe(JaribuTelemetry.OutcomeFailed);
      classSpanCapturedSpan.activityStatusCode.ShouldBe(ActivityStatusCode.Error);
      classSpanCapturedSpan.Tags[JaribuTelemetry.SkippedCountAttribute].ShouldBe("1");

      List<CapturedSpan> tests = telemetryCapture.TestsFor(className);
      tests.Count.ShouldBe(6);

      CapturedSpan passedCapturedSpan = One(tests, nameof(TelemetrySpanFixture.Should_Pass));
      passedCapturedSpan.ParentSpanId.ShouldBe(classSpanCapturedSpan.SpanId);
      passedCapturedSpan.Tags[JaribuTelemetry.OutcomeAttribute].ShouldBe(JaribuTelemetry.OutcomePassed);
      passedCapturedSpan.activityStatusCode.ShouldBe(ActivityStatusCode.Ok);
      passedCapturedSpan.Tags.ContainsKey(JaribuTelemetry.CaseIndexAttribute).ShouldBeFalse();

      CapturedSpan failedCapturedSpan = One(tests, nameof(TelemetrySpanFixture.Should_Fail));
      failedCapturedSpan.Tags[JaribuTelemetry.OutcomeAttribute].ShouldBe(JaribuTelemetry.OutcomeFailed);
      failedCapturedSpan.activityStatusCode.ShouldBe(ActivityStatusCode.Error);

      CapturedSpan skippedCapturedSpan = One(tests, nameof(TelemetrySpanFixture.Should_Skip));
      skippedCapturedSpan.Tags[JaribuTelemetry.OutcomeAttribute].ShouldBe(JaribuTelemetry.OutcomeSkipped);
      skippedCapturedSpan.activityStatusCode.ShouldBe(ActivityStatusCode.Unset);

      CapturedSpan timedOutCapturedSpan = One(tests, nameof(TelemetrySpanFixture.Should_TimeOut));
      timedOutCapturedSpan.Tags[JaribuTelemetry.OutcomeAttribute].ShouldBe(JaribuTelemetry.OutcomeTimedOut);
      timedOutCapturedSpan.activityStatusCode.ShouldBe(ActivityStatusCode.Error);

      CapturedSpan alphaCapturedSpan = One(tests, nameof(TelemetrySpanFixture.Should_EchoInput) + "[0]");
      alphaCapturedSpan.Tags[JaribuTelemetry.CaseIndexAttribute].ShouldBe("0");
      alphaCapturedSpan.Tags[JaribuTelemetry.CaseArgumentsAttribute].ShouldBe("\"alpha\"");
      alphaCapturedSpan.Tags[JaribuTelemetry.MethodAttribute].ShouldBe(nameof(TelemetrySpanFixture.Should_EchoInput));
      alphaCapturedSpan.ParentSpanId.ShouldBe(classSpanCapturedSpan.SpanId);

      CapturedSpan betaCapturedSpan = One(tests, nameof(TelemetrySpanFixture.Should_EchoInput) + "[1]");
      betaCapturedSpan.Tags[JaribuTelemetry.CaseIndexAttribute].ShouldBe("1");
      betaCapturedSpan.Tags[JaribuTelemetry.CaseArgumentsAttribute].ShouldBe("\"beta\"");

      List<CapturedSpan> hooks = telemetryCapture.Children(classSpanCapturedSpan.SpanId, JaribuTelemetry.HookSpanPrefix);
      hooks.ShouldContain(capturedSpan => capturedSpan.Tags[JaribuTelemetry.HookNameAttribute] == JaribuTelemetry.HookSetupOnce);
      hooks.ShouldContain(capturedSpan => capturedSpan.Tags[JaribuTelemetry.HookNameAttribute] == JaribuTelemetry.HookCleanUpOnce);

      List<CapturedSpan> setup = telemetryCapture.Children(passedCapturedSpan.SpanId, JaribuTelemetry.HookSpanPrefix);
      setup.ShouldContain(capturedSpan => capturedSpan.Tags[JaribuTelemetry.HookNameAttribute] == JaribuTelemetry.HookSetup);
      setup.ShouldContain(capturedSpan => capturedSpan.Tags[JaribuTelemetry.HookNameAttribute] == JaribuTelemetry.HookCleanUp);
      telemetryCapture.Children(skippedCapturedSpan.SpanId, JaribuTelemetry.HookSpanPrefix).ShouldBeEmpty();
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task FaultingSetupOnce_Should_MarkTheHookFailed()
    {
      using TelemetryCapture telemetryCapture = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<TelemetryFaultingSetupOnceFixture>(NullSink.Instance);
      testRunStats.Success.ShouldBeFalse();

      string className = typeof(TelemetryFaultingSetupOnceFixture).FullName!;
      CapturedSpan classSpanCapturedSpan = telemetryCapture.ForClass(className).Single(capturedSpan =>
        capturedSpan.Name.StartsWith(JaribuTelemetry.ClassSpanPrefix, StringComparison.Ordinal));
      CapturedSpan hookCapturedSpan = telemetryCapture.Children(classSpanCapturedSpan.SpanId, JaribuTelemetry.HookSpanPrefix)
        .Single(capturedSpan => capturedSpan.Tags[JaribuTelemetry.HookNameAttribute] == JaribuTelemetry.HookSetupOnce);
      hookCapturedSpan.Tags[JaribuTelemetry.OutcomeAttribute].ShouldBe(JaribuTelemetry.OutcomeFailed);
      hookCapturedSpan.activityStatusCode.ShouldBe(ActivityStatusCode.Error);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task TraceParent_Should_ParentTheClassSpan()
    {
      string? previousParent = Environment.GetEnvironmentVariable("TRACEPARENT");
      string? previousState = Environment.GetEnvironmentVariable("TRACESTATE");
      Activity? activity = Activity.Current;
      Environment.SetEnvironmentVariable(
        "TRACEPARENT",
        $"00-{TraceId}-{ParentSpanId}-01");
      Environment.SetEnvironmentVariable("TRACESTATE", "vendor=jaribu");
      Activity.Current = null;
      try
      {
        using TelemetryCapture telemetryCapture = new();
        await TestRunner.RunTestsAsync<TelemetryParentFixture>(NullSink.Instance);
        CapturedSpan classSpanCapturedSpan = telemetryCapture.ForClass(typeof(TelemetryParentFixture).FullName!)
          .Single(capturedSpan => capturedSpan.Name.StartsWith(JaribuTelemetry.ClassSpanPrefix, StringComparison.Ordinal));
        classSpanCapturedSpan.TraceId.ShouldBe(TraceId);
        classSpanCapturedSpan.ParentSpanId.ShouldBe(ParentSpanId);
        CapturedSpan testCapturedSpan = telemetryCapture.TestsFor(typeof(TelemetryParentFixture).FullName!).Single();
        testCapturedSpan.TraceId.ShouldBe(TraceId);
        testCapturedSpan.ParentSpanId.ShouldBe(classSpanCapturedSpan.SpanId);
      }
      finally
      {
        Activity.Current = activity;
        Environment.SetEnvironmentVariable("TRACEPARENT", previousParent);
        Environment.SetEnvironmentVariable("TRACESTATE", previousState);
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task InvalidTraceParent_Should_StartARootSpan()
    {
      string? previousParent = Environment.GetEnvironmentVariable("TRACEPARENT");
      Activity? activity = Activity.Current;
      Environment.SetEnvironmentVariable("TRACEPARENT", "not-a-traceparent");
      Activity.Current = null;
      try
      {
        using TelemetryCapture telemetryCapture = new();
        await TestRunner.RunTestsAsync<TelemetryParentFixture>(NullSink.Instance);
        CapturedSpan capturedSpan = telemetryCapture.ForClass(typeof(TelemetryParentFixture).FullName!)
          .Single(capturedSpan => capturedSpan.Name.StartsWith(JaribuTelemetry.ClassSpanPrefix, StringComparison.Ordinal));
        capturedSpan.ParentSpanId.ShouldBe("0000000000000000");
        capturedSpan.TraceId.ShouldNotBe(TraceId);
      }
      finally
      {
        Activity.Current = activity;
        Environment.SetEnvironmentVariable("TRACEPARENT", previousParent);
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Cancellation_Should_MarkTheSpanCancelled()
    {
      TelemetryCancelFixture.Reset();
      using CancellationTokenSource cancellationTokenSource = new();
      using TelemetryCapture telemetryCapture = new();
      Task<TestRunStats> run = TestRunner.RunTestsAsync<TelemetryCancelFixture>(
        NullSink.Instance,
        cancellationToken: cancellationTokenSource.Token);
      await TelemetryCancelFixture.EnteredTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(5));
      cancellationTokenSource.Cancel();
      try
      {
        TestRunStats testRunStats = await run.WaitAsync(TimeSpan.FromSeconds(5));
        testRunStats.Success.ShouldBeFalse();
      }
      finally
      {
        TelemetryCancelFixture.ReleaseTaskCompletionSource.TrySetResult(true);
      }

      CapturedSpan capturedSpan = telemetryCapture.TestsFor(typeof(TelemetryCancelFixture).FullName!).Single();
      capturedSpan.Tags[JaribuTelemetry.OutcomeAttribute].ShouldBe(JaribuTelemetry.OutcomeCancelled);
      capturedSpan.activityStatusCode.ShouldBe(ActivityStatusCode.Error);
    }

    [Proves(typeof(JaribuTelemetry), nameof(JaribuTelemetry.SetSourceFile))]
    public static async Task SourceFile_Should_StickToTheCurrentJaribuSpan()
    {
      using TelemetryCapture telemetryCapture = new();
      using Activity? activity = JaribuTelemetry.ActivitySource.StartActivity("jaribu.test source");
      activity.ShouldNotBeNull();
      JaribuTelemetry.SetSourceFile("tests/example.cs");
      JaribuTelemetry.SetSourceFile(null);
      activity.SetTag(JaribuTelemetry.OutcomeAttribute, JaribuTelemetry.OutcomePassed);
      activity.Dispose();

      CapturedSpan capturedSpan = telemetryCapture.Spans.Single(capturedSpan => capturedSpan.Name == "jaribu.test source");
      capturedSpan.Tags[JaribuTelemetry.SourceFileAttribute].ShouldBe("tests/example.cs");
      await Task.CompletedTask;
    }

    [KnownTautology("child process asserts the OTLP payload, and a traces endpoint alone stays quiet")]
    public static async Task Endpoint_Should_ExportOnFailureAndStayQuietWhenUnset()
    {
      string root = FindRepoRoot();
      string probe = Path.Combine(
        root,
        "tests",
        "timewarp-jaribu",
        "single-file-tests",
        "core",
        "fixtures",
        "telemetry-export-probe.cs");
      using TelemetryListener currentTelemetryListener = TelemetryListener.Start();
      int exitCode = await LaunchProbe(
        root,
        probe,
        currentTelemetryListener.Endpoint,
        $"00-{TraceId}-{ParentSpanId}-01");
      exitCode.ShouldBe(1);
      byte[] payload = currentTelemetryListener.TakeBody();
      payload.Length.ShouldBeGreaterThan(0);
      Contains(payload, "jaribu.repository.name").ShouldBeTrue();
      Contains(payload, "timewarp-jaribu").ShouldBeTrue();
      Contains(payload, "jaribu.test").ShouldBeTrue();
      Contains(payload, "jaribu.class").ShouldBeTrue();
      Contains(payload, "jaribu.hook").ShouldBeTrue();
      Contains(payload, Convert.FromHexString(TraceId)).ShouldBeTrue();
      Contains(payload, Convert.FromHexString(ParentSpanId)).ShouldBeTrue();

      using TelemetryListener quietTelemetryListener = TelemetryListener.Start();
      int quietExit = await LaunchProbe(
        root,
        probe,
        endpoint: null,
        traceParent: null,
        tracesEndpoint: $"{quietTelemetryListener.Endpoint}/v1/traces");
      quietExit.ShouldBe(1);
      byte[] quietPayload = quietTelemetryListener.TakeBody();
      quietPayload.Length.ShouldBe(0);
    }

    [KnownTautology("counts test span names in the OTLP batches received from the child process")]
    public static async Task Endpoint_Should_ExportEveryCaseInAFastRun()
    {
      string root = FindRepoRoot();
      string probe = Path.Combine(
        root, "tests", "timewarp-jaribu", "single-file-tests", "core", "fixtures", "telemetry-export-probe.cs");
      using TelemetryListener telemetryListener = TelemetryListener.Start(delayFirstResponse: true);
      int exitCode = await LaunchProbe(root, probe, telemetryListener.Endpoint, traceParent: null, burst: true);
      exitCode.ShouldBe(0);
      telemetryListener.TakeBody().AsSpan().Count("jaribu.test BurstProbe.Should_Pass"u8).ShouldBe(4096);
    }

    private static CapturedSpan One(List<CapturedSpan> tests, string suffix)
    {
      return tests.Single(capturedSpan => capturedSpan.Name.EndsWith(suffix, StringComparison.Ordinal));
    }

    private static Task<int> LaunchProbe(
      string root,
      string probe,
      string? endpoint,
      string? traceParent,
      string? tracesEndpoint = null,
      bool burst = false)
    {
      bool export = endpoint is not null || tracesEndpoint is not null;
      return DotNet.Builder()
        .WithArguments("run", probe)
        .WithWorkingDirectory(root)
        .WithEnvironmentVariable("JARIBU_PROBE_BURST", burst ? "1" : "0")
        .WithEnvironmentVariable("OTEL_BSP_MAX_QUEUE_SIZE", string.Empty)
        .WithEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT", endpoint ?? string.Empty)
        .WithEnvironmentVariable(
          "OTEL_EXPORTER_OTLP_TRACES_ENDPOINT",
          tracesEndpoint ?? endpoint ?? string.Empty)
        .WithEnvironmentVariable(
          "OTEL_EXPORTER_OTLP_PROTOCOL",
          export ? "http/protobuf" : string.Empty)
        .WithEnvironmentVariable("TRACEPARENT", traceParent ?? string.Empty)
        .WithNoValidation()
        .WithTimeout(TimeSpan.FromMinutes(3))
        .RunAsync();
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

    private static bool Contains(byte[] haystack, string needle)
    {
      return Contains(haystack, System.Text.Encoding.UTF8.GetBytes(needle));
    }

    private static bool Contains(byte[] haystack, byte[] needle)
    {
      return haystack.AsSpan().IndexOf(needle) >= 0;
    }
  }
}
