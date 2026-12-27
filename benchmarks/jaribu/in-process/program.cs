#region Purpose
// Hosts BenchmarkDotNet for in-process Jaribu runner timings, and the `--metric` sample `dev benchmark run` reads.
#endregion

#region Design
// `--metric <name>` prints one `ns=` sample and does not start BenchmarkDotNet.
// `dev benchmark run` is that path. With no `--metric`, BenchmarkSwitcher.Run
// returns a sequence of summaries. A critical validation error, a failed report,
// or an empty run (unknown option, no match) exits 1.
#endregion

Environment.SetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT", null);
Environment.SetEnvironmentVariable("JARIBU_DURATIONS", "0");

int metricIndex = Array.FindIndex(args, argument => string.Equals(argument, "--metric", StringComparison.Ordinal));
if (metricIndex >= 0)
{
  if (metricIndex + 1 >= args.Length || args[metricIndex + 1].StartsWith('-', StringComparison.Ordinal))
  {
    await Terminal.Error.WriteLineAsync("Pass a workload name after --metric.").ConfigureAwait(false);
    return 1;
  }

  return await MetricSample.RunAsync(args[metricIndex + 1]).ConfigureAwait(false);
}

IEnumerable<Summary> summaries = BenchmarkSwitcher.FromAssembly(typeof(JaribuRunnerBench).Assembly).Run(args);
int failed = 0;
int seen = 0;
foreach (Summary summary in summaries)
{
  seen++;
  if (summary.HasCriticalValidationErrors)
  {
    failed++;
  }

  foreach (BenchmarkReport benchmarkReport in summary.Reports)
  {
    if (!benchmarkReport.Success)
    {
      failed++;
    }
  }
}

return failed == 0 && seen > 0 ? 0 : 1;
