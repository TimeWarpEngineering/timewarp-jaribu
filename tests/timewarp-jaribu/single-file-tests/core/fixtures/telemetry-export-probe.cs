#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Child process that exports a burst of passing cases or a small failing run.
#endregion

#region Design
// The parent test sets OTEL_EXPORTER_OTLP_ENDPOINT and TRACEPARENT.
// The burst uses one outer run to keep nested class runs from flushing between cases.
// A failing case keeps the process exit at 1 so the parent can see a flush
// that still happened.
#endregion

using TimeWarp.Jaribu;

if (Environment.GetEnvironmentVariable("JARIBU_PROBE_BURST") == "1")
{
  using IDisposable runDisposable = JaribuTelemetry.BeginRun();
  for (int index = 0; index < 4096; index++)
  {
    TestRunStats testRunStats = await TestRunner.RunTestsAsync<BurstProbe>(NullSink.Instance);
    if (testRunStats.PassedCount != 1)
    {
      return 1;
    }
  }

  return 0;
}

return await TestRunner.RunTests<TelemetryExportProbe>();

public class BurstProbe
{
  public static Task Should_Pass() => Task.CompletedTask;
}

public class TelemetryExportProbe
{
  public static Task Setup() => Task.CompletedTask;

  public static Task CleanUp() => Task.CompletedTask;

  public static async Task Should_Pass()
  {
    await Task.CompletedTask;
  }

  public static Task Should_Fail()
  {
    throw new InvalidOperationException("telemetry export failure");
  }
}
