#region Purpose
// Fixtures and capture types for the telemetry tests. These classes are not registered.
#endregion

#region Design
// The meta-test file includes this sibling. The MTP project lists it because a
// normal project ignores #:include.
#endregion

namespace TestRunner_;

using System.Net;
using System.Net.Sockets;

  public class TelemetrySpanFixture
  {
    public static Task SetupOnce() => Task.CompletedTask;

    public static Task CleanUpOnce() => Task.CompletedTask;

    public static Task Setup() => Task.CompletedTask;

    public static Task CleanUp() => Task.CompletedTask;

    public static async Task Should_Pass()
    {
      await Task.CompletedTask;
    }

    public static Task Should_Fail()
    {
      throw new InvalidOperationException("telemetry failure");
    }

    [Skip("not this run")]
    public static async Task Should_Skip()
    {
      await Task.CompletedTask;
    }

    [Timeout(200)]
    public static async Task Should_TimeOut()
    {
      await Task.Delay(TimeSpan.FromSeconds(3));
    }

    [Input("alpha")]
    [Input("beta")]
    public static async Task Should_EchoInput(string value)
    {
      value.ShouldNotBeNullOrEmpty();
      await Task.CompletedTask;
    }
  }

  public class TelemetryFaultingSetupOnceFixture
  {
    public static async Task SetupOnce()
    {
      await Task.Yield();
      throw new InvalidOperationException("setup once failed");
    }

    public static async Task Should_Pass()
    {
      await Task.CompletedTask;
    }
  }

  public class TelemetryParentFixture
  {
    public static async Task Should_Pass()
    {
      await Task.CompletedTask;
    }
  }

  public class TelemetryCancelFixture
  {
    public static TaskCompletionSource<bool> EnteredTaskCompletionSource { get; private set; } = NewSource();

    public static TaskCompletionSource<bool> ReleaseTaskCompletionSource { get; private set; } = NewSource();

    public static void Reset()
    {
      EnteredTaskCompletionSource = NewSource();
      ReleaseTaskCompletionSource = NewSource();
    }

    public static async Task Should_Wait()
    {
      EnteredTaskCompletionSource.TrySetResult(true);
      await ReleaseTaskCompletionSource.Task;
    }

    private static TaskCompletionSource<bool> NewSource()
    {
      return new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    }
  }

  internal sealed class TelemetryCapture : IDisposable
  {
    private readonly ActivityListener ActivityListener;
    private readonly object Gate = new();

    public TelemetryCapture()
    {
      ActivityListener = new ActivityListener
      {
        ShouldListenTo = static activitySource => activitySource.Name == JaribuTelemetry.ActivitySourceName,
        Sample = static (ref ActivityCreationOptions<ActivityContext> _) =>
          ActivitySamplingResult.AllDataAndRecorded,
        ActivityStopped = OnStopped
      };
      ActivitySource.AddActivityListener(ActivityListener);
    }

    public List<CapturedSpan> Spans { get; } = [];

    public void Dispose() => ActivityListener.Dispose();

    public List<CapturedSpan> ForClass(string className)
    {
      return
      [
        .. Spans.Where(capturedSpan =>
          capturedSpan.Tags.TryGetValue(JaribuTelemetry.ClassAttribute, out string? value) &&
          value == className)
      ];
    }

    public List<CapturedSpan> TestsFor(string className)
    {
      return
      [
        .. ForClass(className).Where(capturedSpan =>
          capturedSpan.Name.StartsWith(JaribuTelemetry.TestSpanPrefix, StringComparison.Ordinal))
      ];
    }

    public List<CapturedSpan> Children(string parentSpanId, string namePrefix)
    {
      return
      [
        .. Spans.Where(capturedSpan =>
          capturedSpan.ParentSpanId == parentSpanId &&
          capturedSpan.Name.StartsWith(namePrefix, StringComparison.Ordinal))
      ];
    }

    private void OnStopped(Activity activity)
    {
      Dictionary<string, string> tags = [];
      foreach (KeyValuePair<string, object?> keyValuePair in activity.TagObjects)
      {
        if (keyValuePair.Value is not null)
        {
          tags[keyValuePair.Key] = Convert.ToString(keyValuePair.Value, CultureInfo.InvariantCulture) ?? string.Empty;
        }
      }

      CapturedSpan capturedSpan = new(
        activity.DisplayName,
        activity.SpanId.ToHexString(),
        activity.ParentSpanId.ToHexString(),
        activity.TraceId.ToHexString(),
        activity.Status,
        tags);
      lock (Gate)
      {
        Spans.Add(capturedSpan);
      }
    }
  }

  internal readonly record struct CapturedSpan(
    string Name,
    string SpanId,
    string ParentSpanId,
    string TraceId,
    ActivityStatusCode activityStatusCode,
    Dictionary<string, string> Tags);

  internal sealed class TelemetryListener : IDisposable
  {
    private readonly HttpListener HttpListener;
    private readonly List<byte> Body = [];
    private readonly object Gate = new();

    private TelemetryListener(HttpListener httpListener, int port, bool delayFirstResponse)
    {
      HttpListener = httpListener;
      Endpoint = $"http://127.0.0.1:{port.ToString(CultureInfo.InvariantCulture)}";
      _ = AcceptAsync(delayFirstResponse);
    }

    public string Endpoint { get; }

    public static TelemetryListener Start(bool delayFirstResponse = false)
    {
      using TcpListener tcpListener = new(IPAddress.Loopback, 0);
      tcpListener.Start();
      int port = ((IPEndPoint)tcpListener.LocalEndpoint).Port;
      tcpListener.Stop();
      HttpListener? httpListener = new();
      try
      {
        httpListener.Prefixes.Add($"http://127.0.0.1:{port.ToString(CultureInfo.InvariantCulture)}/");
        httpListener.Start();
        TelemetryListener telemetryListener = new(httpListener, port, delayFirstResponse);
        httpListener = null;
        return telemetryListener;
      }
      finally
      {
        httpListener?.Close();
      }
    }

    public byte[] TakeBody()
    {
      lock (Gate)
      {
        return [.. Body];
      }
    }

    private async Task AcceptAsync(bool delayFirstResponse)
    {
      while (HttpListener.IsListening)
      {
        try
        {
          HttpListenerContext httpListenerContext = await HttpListener.GetContextAsync();
          using MemoryStream memoryStream = new();
          await httpListenerContext.Request.InputStream.CopyToAsync(memoryStream);
          lock (Gate)
          {
            Body.AddRange(memoryStream.ToArray());
          }

          if (delayFirstResponse)
          {
            delayFirstResponse = false;
            await Task.Delay(TimeSpan.FromSeconds(1));
          }

          httpListenerContext.Response.StatusCode = 200;
          httpListenerContext.Response.Close();
        }
        catch (Exception) when (!HttpListener.IsListening)
        {
          break;
        }
      }
    }

    public void Dispose()
    {
      HttpListener.Stop();
      HttpListener.Close();
    }
  }
