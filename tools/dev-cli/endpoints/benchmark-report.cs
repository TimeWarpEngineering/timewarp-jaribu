#region Purpose
// Writes benchmarks/results/<date>-<sha>.md and the latest.md copy.
#endregion

#region Design
// Warm median is the middle sorted sample (the mean of the two middle samples when the
// count is even). Per-test mean divides that median by the case count. Marginal per-test
// subtracts the 1,000-case warm median from the 10,000-case warm median and divides by 9,000.
// That marginal value assumes linear per-test cost. A host that scales with class size
// reports a class-size-dependent number. Time-to-first-test is the earlier of the captured
// BENCH first line and the signal file's last write. The runtime line is the test process.
// InProcessMs keeps three decimal places below one millisecond so short
// runs remain distinguishable when one decimal place would show 0.0.
#endregion

namespace DevCli.Commands;

internal static class BenchmarkReport
{
  internal static string Write(
    string repo,
    string sha,
    string shortSha,
    string sdk,
    string? runtime,
    string specId,
    int warmRuns,
    IReadOnlyDictionary<string, string> versions,
    IReadOnlyList<WorkloadResult> results,
    IReadOnlyList<InProcessRow> inProcess)
  {
    string date = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    StringBuilder stringBuilder = new();
    stringBuilder.AppendLine("# Benchmark results");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("Numbers from one serial run. Build time is not included in cold or warm.");
    stringBuilder.AppendLine("The measured commit is the commit that was checked out while the processes ran.");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("- Measured at: `" + sha + "`");
    stringBuilder.AppendLine("- Date (UTC): " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "Z");
    stringBuilder.AppendLine("- Spec: " + specId);
    stringBuilder.AppendLine("- SDK: " + sdk);
    stringBuilder.AppendLine("- Runtime: " + (string.IsNullOrWhiteSpace(runtime) ? "n/a" : runtime));
    stringBuilder.AppendLine("- Comparability: compare these numbers only with a run on this SDK band.");
    stringBuilder.AppendLine("- OS: " + RuntimeInformation.OSDescription);
    stringBuilder.AppendLine("- Processors: " + Environment.ProcessorCount.ToString(CultureInfo.InvariantCulture));
    stringBuilder.AppendLine("- Warm launches: " + warmRuns.ToString(CultureInfo.InvariantCulture));
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("## Versions");
    stringBuilder.AppendLine();
    foreach (KeyValuePair<string, string> keyValuePair in versions.OrderBy(versionKeyValuePair => versionKeyValuePair.Key, StringComparer.Ordinal))
    {
      stringBuilder.AppendLine("- " + keyValuePair.Key + " " + keyValuePair.Value);
    }

    AppendWallClock(stringBuilder, results);
    AppendResources(stringBuilder, results);
    AppendMarginal(stringBuilder, results);
    AppendInProcess(stringBuilder, inProcess);

    string text = stringBuilder.ToString();
    string directory = Path.Combine(repo, "benchmarks", "results");
    Directory.CreateDirectory(directory);
    string path = Path.Combine(directory, date + "-" + shortSha + ".md");
    File.WriteAllText(path, text);
    File.WriteAllText(Path.Combine(directory, "latest.md"), text);
    return path;
  }

  private static void AppendWallClock(StringBuilder stringBuilder, IReadOnlyList<WorkloadResult> results)
  {
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("## Wall-clock");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("| Host | Workload | Cases | Build ms | Cold ms | Warm median ms | Warm min ms | Warm max ms | Per-test µs |");
    stringBuilder.AppendLine("| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");
    foreach (WorkloadResult workloadResult in results)
    {
      double[] walls = Walls(workloadResult.Warm);
      double median = Median(walls);
      double perTest = workloadResult.Cases == 0 ? 0 : median / workloadResult.Cases * 1000d;
      stringBuilder.Append("| ").Append(workloadResult.Host);
      stringBuilder.Append(" | ").Append(workloadResult.Workload);
      stringBuilder.Append(" | ").Append(workloadResult.Cases.ToString(CultureInfo.InvariantCulture));
      stringBuilder.Append(" | ").Append(Ms(workloadResult.BuildMs));
      stringBuilder.Append(" | ").Append(Ms(workloadResult.TimedSample.WallMs));
      stringBuilder.Append(" | ").Append(Ms(median));
      stringBuilder.Append(" | ").Append(Ms(Min(walls)));
      stringBuilder.Append(" | ").Append(Ms(Max(walls)));
      stringBuilder.Append(" | ").Append(Us(perTest));
      stringBuilder.AppendLine(" |");
    }
  }

  private static void AppendResources(StringBuilder stringBuilder, IReadOnlyList<WorkloadResult> results)
  {
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("## Time-to-first-test, working set, allocations");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("Time-to-first-test is the earlier of the captured `BENCH first` line and the signal file's last-write time, measured from process start (capture end minus process runtime). A negative delta is 0. When only one signal exists, that one is used.");
    stringBuilder.AppendLine("Peak bytes are the sampled sum of `VmRSS`. A launch shorter than the 15 ms sample can report 0.");
    stringBuilder.AppendLine("Allocated bytes are the `BENCH allocated_bytes` probe delta.");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("| Host | Workload | TTFT cold ms | TTFT warm median ms | Cold peak | Warm peak | Cold allocated | Warm allocated median |");
    stringBuilder.AppendLine("| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |");
    foreach (WorkloadResult workloadResult in results)
    {
      stringBuilder.Append("| ").Append(workloadResult.Host);
      stringBuilder.Append(" | ").Append(workloadResult.Workload);
      stringBuilder.Append(" | ").Append(MsOrBlank(workloadResult.TimedSample.TtftMs));
      stringBuilder.Append(" | ").Append(MsOrBlank(MedianNullable(Ttfts(workloadResult.Warm))));
      stringBuilder.Append(" | ").Append(Bytes(workloadResult.TimedSample.PeakBytes));
      stringBuilder.Append(" | ").Append(Bytes(MaxPeak(workloadResult.Warm)));
      stringBuilder.Append(" | ").Append(BytesOrBlank(workloadResult.TimedSample.AllocatedBytes));
      stringBuilder.Append(" | ").Append(BytesOrBlank(MedianNullable(Allocated(workloadResult.Warm))));
      stringBuilder.AppendLine(" |");
    }
  }

  private static void AppendMarginal(StringBuilder stringBuilder, IReadOnlyList<WorkloadResult> results)
  {
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("## Marginal per-test");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("`(warm volume-10k − warm volume-1k) / 9000` microseconds. Shared startup drops out when per-test cost is linear. A host whose cost grows with methods per class reports a class-size-dependent value, not a constant. A host needs both volume rows.");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("| Host | Volume-1k warm ms | Volume-10k warm ms | Marginal µs |");
    stringBuilder.AppendLine("| --- | ---: | ---: | ---: |");
    foreach (string host in results.Select(workloadResult => workloadResult.Host).Distinct(StringComparer.Ordinal))
    {
      WorkloadResult? smallWorkloadResult = Find(results, host, "volume-1k");
      WorkloadResult? largeWorkloadResult = Find(results, host, "volume-10k");
      if (smallWorkloadResult is null || largeWorkloadResult is null)
      {
        continue;
      }

      double smallMedian = Median(Walls(smallWorkloadResult.Warm));
      double largeMedian = Median(Walls(largeWorkloadResult.Warm));
      double marginal = (largeMedian - smallMedian) / 9000d * 1000d;
      stringBuilder.Append("| ").Append(host);
      stringBuilder.Append(" | ").Append(Ms(smallMedian));
      stringBuilder.Append(" | ").Append(Ms(largeMedian));
      stringBuilder.Append(" | ").Append(Us(marginal));
      stringBuilder.AppendLine(" |");
    }
  }

  private static void AppendInProcess(StringBuilder stringBuilder, IReadOnlyList<InProcessRow> inProcess)
  {
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("## Jaribu in-process");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("BenchmarkDotNet `ShortRunJob` and `MemoryDiagnoser` call `RunTestsAsync` with `NullSink`. Means are milliseconds.");
    stringBuilder.AppendLine();
    if (inProcess.Count == 0)
    {
      stringBuilder.AppendLine("Skipped.");
      stringBuilder.AppendLine();
      return;
    }

    stringBuilder.AppendLine("| Benchmark | Mean ms | Allocated bytes |");
    stringBuilder.AppendLine("| --- | ---: | ---: |");
    foreach (InProcessRow inProcessRow in inProcess)
    {
      stringBuilder.Append("| ").Append(inProcessRow.Name.Replace("|", "\\|", StringComparison.Ordinal));
      stringBuilder.Append(" | ").Append(InProcessMs(inProcessRow.MeanMs));
      stringBuilder.Append(" | ").Append(BytesOrBlank(inProcessRow.AllocatedBytes));
      stringBuilder.AppendLine(" |");
    }

    stringBuilder.AppendLine();
  }

  private static WorkloadResult? Find(IReadOnlyList<WorkloadResult> results, string host, string workload)
  {
    foreach (WorkloadResult workloadResult in results)
    {
      if (string.Equals(workloadResult.Host, host, StringComparison.Ordinal)
        && string.Equals(workloadResult.Workload, workload, StringComparison.Ordinal))
      {
        return workloadResult;
      }
    }

    return null;
  }

  private static double[] Walls(IReadOnlyList<TimedSample> samples)
  {
    double[] values = new double[samples.Count];
    for (int index = 0; index < samples.Count; index++)
    {
      values[index] = samples[index].WallMs;
    }

    return values;
  }

  private static List<double> Ttfts(IReadOnlyList<TimedSample> samples)
  {
    List<double> values = [];
    foreach (TimedSample timedSample in samples)
    {
      if (timedSample.TtftMs is double value)
      {
        values.Add(value);
      }
    }

    return values;
  }

  private static List<double> Allocated(IReadOnlyList<TimedSample> samples)
  {
    List<double> values = [];
    foreach (TimedSample timedSample in samples)
    {
      if (timedSample.AllocatedBytes is long bytes)
      {
        values.Add(bytes);
      }
    }

    return values;
  }

  private static long MaxPeak(IReadOnlyList<TimedSample> samples)
  {
    long peak = 0;
    foreach (TimedSample timedSample in samples)
    {
      if (timedSample.PeakBytes > peak)
      {
        peak = timedSample.PeakBytes;
      }
    }

    return peak;
  }

  private static double Median(double[] values)
  {
    if (values.Length == 0)
    {
      return 0;
    }

    double[] sorted = [.. values];
    Array.Sort(sorted);
    int mid = sorted.Length / 2;
    if (sorted.Length % 2 == 1)
    {
      return sorted[mid];
    }

    return (sorted[mid - 1] + sorted[mid]) / 2d;
  }

  private static double? MedianNullable(List<double> values)
  {
    if (values.Count == 0)
    {
      return null;
    }

    return Median([.. values]);
  }

  private static double Min(double[] values)
  {
    double min = values[0];
    for (int index = 1; index < values.Length; index++)
    {
      if (values[index] < min)
      {
        min = values[index];
      }
    }

    return min;
  }

  private static double Max(double[] values)
  {
    double max = values[0];
    for (int index = 1; index < values.Length; index++)
    {
      if (values[index] > max)
      {
        max = values[index];
      }
    }

    return max;
  }

  private static string Ms(double value) => value.ToString("F1", CultureInfo.InvariantCulture);

  private static string InProcessMs(double value) =>
    value.ToString(value < 1d ? "F3" : "F1", CultureInfo.InvariantCulture);

  private static string Us(double value) => value.ToString("F2", CultureInfo.InvariantCulture);

  private static string MsOrBlank(double? value)
    => value is double number ? Ms(number) : "n/a";

  private static string Bytes(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

  private static string BytesOrBlank(long? value)
    => value is long number ? Bytes(number) : "n/a";

  private static string BytesOrBlank(double? value)
    => value is double number ? Bytes((long)number) : "n/a";
}
