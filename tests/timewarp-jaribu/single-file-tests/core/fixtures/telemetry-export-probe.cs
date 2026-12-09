#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Child process that exports one passing and one failing test span.
#endregion

#region Design
// The parent test sets OTEL_EXPORTER_OTLP_ENDPOINT and TRACEPARENT.
// A failing case keeps the process exit at 1 so the parent can see a flush
// that still happened.
#endregion

using TimeWarp.Jaribu;

return await TestRunner.RunTests<TelemetryExportProbe>();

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
