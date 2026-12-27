#region Purpose
// Prints one nanoseconds-per-test sample for `dev benchmark run`.
#endregion

Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT", null);
Environment.SetEnvironmentVariable("JARIBU_DURATIONS", "0");

if (args is not ["--metric", string name] || string.IsNullOrWhiteSpace(name) || name.StartsWith('-', StringComparison.Ordinal))
{
  await Terminal.Error.WriteLineAsync("Pass a workload name after --metric.").ConfigureAwait(false);
  return 1;
}

return await MetricSample.RunAsync(name).ConfigureAwait(false);
