namespace TimeWarp.Jaribu;

#region Purpose
// OTLP export for the test process, and the trace context handed to a relaunched child.
#endregion

#region Design
// The exporter exists only when OTEL_EXPORTER_OTLP_ENDPOINT is set. AddOtlpExporter
// reads that variable and OTEL_EXPORTER_OTLP_PROTOCOL. OTEL_SERVICE_NAME overrides
// the default service name TimeWarp.Jaribu. A failed builder does not fail the run.
// A fast suite can finish thousands of cases and hooks before the first OTLP batch returns.
// Jaribu raises the SDK queue default from 2,048 to 32,768 spans.
// Set OTEL_BSP_MAX_QUEUE_SIZE to override the Jaribu default.
// jaribu.repository.name identifies the repository across worktrees by Git origin.
// Without an origin, the resource uses the checkout directory name.
// EnterRun / ExitRun nest. The outermost exit ForceFlush-es, including a failing run.
// BeginRun is that scope for a host. The MTP adapter holds one across its class loop.
// Process exit flushes again so a host that skips the return path still exports.
// The outermost enter also opens the durations file. The matching exit writes it, then flushes.
// ApplyTraceContext copies the ambient span, or the current TRACEPARENT, onto a
// coverage relaunch so the grandchild stays on the same trace.
#endregion

public static partial class JaribuTelemetry
{
  private const int SpanQueueCapacity = 32768;
  private const int FlushTimeoutMilliseconds = 10000;

  private static readonly object Gate = new();
  private static readonly AsyncLocal<int> AsyncLocal = new();
  private static int ProviderState;
  private static TracerProvider? TracerProvider;

  public static IDisposable BeginRun()
  {
    EnterRun();
    return new RunScope();
  }

  internal static void EnterRun()
  {
    if (AsyncLocal.Value == 0)
    {
      JaribuDurations.BeginOuter();
    }

    EnsureStarted();
    AsyncLocal.Value++;
  }

  internal static void ExitRun()
  {
    int depth = AsyncLocal.Value - 1;
    if (depth < 0)
    {
      depth = 0;
    }

    AsyncLocal.Value = depth;
    if (depth == 0)
    {
      JaribuDurations.EndOuter();
      Flush();
    }
  }

  internal static ShellBuilder ApplyTraceContext(ShellBuilder shellBuilder)
  {
    ArgumentNullException.ThrowIfNull(shellBuilder);
    string? traceparent = CurrentTraceParent();
    if (traceparent is null)
    {
      return shellBuilder;
    }

    shellBuilder = shellBuilder.WithEnvironmentVariable("TRACEPARENT", traceparent);
    string? tracestate = Activity.Current?.TraceStateString;
    if (string.IsNullOrEmpty(tracestate))
    {
      tracestate = Environment.GetEnvironmentVariable("TRACESTATE");
    }

    if (!string.IsNullOrEmpty(tracestate))
    {
      shellBuilder = shellBuilder.WithEnvironmentVariable("TRACESTATE", tracestate);
    }

    return shellBuilder;
  }

  private static void EnsureStarted()
  {
    if (Volatile.Read(ref ProviderState) == 1)
    {
      return;
    }

    lock (Gate)
    {
      if (ProviderState == 1)
      {
        return;
      }

      RunExporter(
        () =>
        {
          string? endpoint = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT");
          if (!string.IsNullOrWhiteSpace(endpoint))
          {
            TracerProvider = BuildProvider();
            AppDomain.CurrentDomain.ProcessExit += OnProcessExit;
          }
        },
        "did not start the OTLP exporter");

      ProviderState = 1;
    }
  }

  private static TracerProvider BuildProvider()
  {
    ResourceBuilder resourceBuilder = ResourceBuilder.CreateDefault();
    if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OTEL_SERVICE_NAME")))
    {
      resourceBuilder = resourceBuilder.AddService(ActivitySourceName);
    }

    try
    {
      string? repository = Git.GetRepositoryNameAsync().GetAwaiter().GetResult();
      if (!string.IsNullOrWhiteSpace(repository))
      {
        resourceBuilder.AddAttributes([new KeyValuePair<string, object>("jaribu.repository.name", repository)]);
      }
    }
    catch (System.ComponentModel.Win32Exception win32Exception)
    {
      ReportExporter("could not resolve the Git repository", win32Exception);
    }

    return Sdk.CreateTracerProviderBuilder()
      .AddSource(ActivitySourceName)
      .SetResourceBuilder(resourceBuilder)
      .AddOtlpExporter(otlpExporterOptions =>
      {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OTEL_BSP_MAX_QUEUE_SIZE")))
        {
          otlpExporterOptions.BatchExportProcessorOptions.MaxQueueSize = SpanQueueCapacity;
        }
      })
      .Build();
  }

  private static void Flush()
  {
    TracerProvider? tracerProvider = TracerProvider;
    if (tracerProvider is null)
    {
      return;
    }

    lock (Gate)
    {
      RunExporter(
        () => tracerProvider.ForceFlush(FlushTimeoutMilliseconds),
        "did not flush spans");
    }
  }

  private static void RunExporter(Action action, string failure)
  {
    try
    {
      action();
    }
    catch (ArgumentException argumentException)
    {
      ReportExporter(failure, argumentException);
    }
    catch (FormatException formatException)
    {
      ReportExporter(failure, formatException);
    }
    catch (IOException iOException)
    {
      ReportExporter(failure, iOException);
    }
    catch (InvalidOperationException invalidOperationException)
    {
      ReportExporter(failure, invalidOperationException);
    }
    catch (NotSupportedException notSupportedException)
    {
      ReportExporter(failure, notSupportedException);
    }
    catch (System.Net.Http.HttpRequestException httpRequestException)
    {
      ReportExporter(failure, httpRequestException);
    }
    catch (TimeoutException timeoutException)
    {
      ReportExporter(failure, timeoutException);
    }
  }

  private static void ReportExporter(string failure, Exception exception)
  {
    Trace.TraceError("TimeWarp.Jaribu {0}: {1}", failure, exception.Message);
  }

  private static void OnProcessExit(object? sender, EventArgs eventArgs)
  {
    Flush();
    lock (Gate)
    {
      TracerProvider?.Dispose();
      TracerProvider = null;
    }
  }

  private sealed class RunScope : IDisposable
  {
    private int Disposed;

    public void Dispose()
    {
      if (Interlocked.Exchange(ref Disposed, 1) == 0)
      {
        ExitRun();
      }
    }
  }

  private static string? CurrentTraceParent()
  {
    Activity? activity = Activity.Current;
    if (activity is not null && activity.TraceId != default && activity.SpanId != default)
    {
      string flags = activity.ActivityTraceFlags.HasFlag(ActivityTraceFlags.Recorded) ? "01" : "00";
      return string.Concat(
        "00-",
        activity.TraceId.ToHexString(),
        "-",
        activity.SpanId.ToHexString(),
        "-",
        flags);
    }

    string? traceparent = Environment.GetEnvironmentVariable("TRACEPARENT");
    if (string.IsNullOrWhiteSpace(traceparent))
    {
      return null;
    }

    if (!ActivityContext.TryParse(traceparent, null, isRemote: true, out ActivityContext activityContext))
    {
      return null;
    }

    if (activityContext.TraceId == default || activityContext.SpanId == default)
    {
      return null;
    }

    return traceparent;
  }
}
