#region Purpose
// Builds one workload and times cold and warm process launches.
#endregion

#region Design
// Wall-clock is CommandOutput.RunTime. Process start is capture end minus that
// runtime. Time-to-first-test is the earlier of the BENCH first line and the
// signal file's last write, measured from process start. A negative delta is 0.
// When only one signal exists, that one is used. A non-zero exit or a missing
// BENCH first signal fails the launch. The runfile host passes -c Release on
// the cache fill and on every timed launch, the same configuration as the
// project hosts. BENCH runtime is the test process FrameworkDescription.
// LaunchAsync omits --nologo for project runs because TimeWarp.Fixie
// interprets extra arguments as tag filters. Its finally block stops
// the working set sampler even when the launch throws.
#endregion

namespace DevCli.Commands;

internal static class BenchmarkMeasure
{
  private static readonly TimeSpan LaunchLimit = TimeSpan.FromMinutes(20);

  internal static async Task<double> BuildProjectAsync(
    string repo,
    BenchHost benchHost,
    string workload,
    CancellationToken cancellationToken)
  {
    string project = Path.Combine(repo, benchHost.ProjectRelative);
    string[] arguments =
    [
      "build",
      project,
      "-c",
      "Release",
      "-p:BenchWorkload=" + workload,
      "--nologo"
    ];
    Stopwatch stopwatch = Stopwatch.StartNew();
    CommandOutput commandOutput = await RunAsync(
      repo,
      arguments,
      token: null,
      signal: null,
      allocation: null,
      LaunchLimit,
      cancellationToken);
    stopwatch.Stop();
    if (!commandOutput.Success)
    {
      throw new InvalidOperationException(Failure(benchHost.Id, workload, "build", commandOutput));
    }

    return stopwatch.Elapsed.TotalMilliseconds;
  }

  internal static async Task<double> WarmRunfileCacheAsync(
    string repo,
    string workload,
    CancellationToken cancellationToken)
  {
    Stopwatch stopwatch = Stopwatch.StartNew();
    CommandOutput commandOutput = await RunAsync(
      repo,
      RunfileArguments(repo, workload),
      token: null,
      signal: null,
      allocation: null,
      LaunchLimit,
      cancellationToken);
    stopwatch.Stop();
    if (!commandOutput.Success || !SawFirst(commandOutput, signal: null))
    {
      throw new InvalidOperationException(Failure("jaribu-runfile", workload, "cache", commandOutput));
    }

    return stopwatch.Elapsed.TotalMilliseconds;
  }

  internal static async Task<TimedSample> LaunchAsync(
    string repo,
    BenchHost benchHost,
    string workload,
    CancellationToken cancellationToken)
  {
    string token = "jaribu-bench-" + Guid.NewGuid().ToString("N");
    string signal = Path.Combine(Path.GetTempPath(), token + ".first");
    string allocation = Path.Combine(Path.GetTempPath(), token + ".alloc");
    string[] arguments = benchHost.BenchHostKind switch
    {
      BenchHostKind.Runfile => RunfileArguments(repo, workload),
      BenchHostKind.DotnetTest =>
      [
        "test",
        Path.Combine(repo, benchHost.ProjectRelative),
        "-c", "Release",
        "--no-build",
        "--no-restore",
        "-p:BenchWorkload=" + workload,
        "--nologo"
      ],
      _ =>
      [
        "run",
        "--project", Path.Combine(repo, benchHost.ProjectRelative),
        "-c", "Release",
        "--no-build",
        "--no-restore",
        "-p:BenchWorkload=" + workload
      ]
    };

    using WorkingSetSampler workingSetSampler = new(token);
    workingSetSampler.Start();
    CommandOutput commandOutput;
    long peak;
    try
    {
      commandOutput = await RunAsync(repo, arguments, token, signal, allocation, LaunchLimit, cancellationToken);
    }
    finally
    {
      peak = await workingSetSampler.StopAsync();
    }

    if (!commandOutput.Success || !SawFirst(commandOutput, signal))
    {
      TryDelete(signal);
      TryDelete(allocation);
      throw new InvalidOperationException(Failure(benchHost.Id, workload, "launch", commandOutput));
    }

    DateTimeOffset started = DateTimeOffset.UtcNow - commandOutput.RunTime;
    double? lineTtft = null;
    long? allocated = null;
    string? runtime = null;
    foreach (OutputLine outputLine in commandOutput.OutputLines)
    {
      if (outputLine.Text.Contains("BENCH first", StringComparison.Ordinal))
      {
        double ms = (outputLine.Timestamp - started).TotalMilliseconds;
        if (ms < 0)
        {
          ms = 0;
        }

        if (lineTtft is null || ms < lineTtft)
        {
          lineTtft = ms;
        }
      }

      ReadProbeMarkers(outputLine.Text, ref allocated, ref runtime);
    }

    double? fileTtft = null;
    if (File.Exists(signal))
    {
      double ms = (File.GetLastWriteTimeUtc(signal) - started).TotalMilliseconds;
      fileTtft = ms < 0 ? 0 : ms;
    }

    if (File.Exists(allocation))
    {
      foreach (string raw in File.ReadAllLines(allocation))
      {
        ReadProbeMarkers(raw, ref allocated, ref runtime);
      }
    }

    TryDelete(signal);
    TryDelete(allocation);

    return new TimedSample
    {
      WallMs = commandOutput.RunTime.TotalMilliseconds,
      TtftMs = Earlier(lineTtft, fileTtft),
      AllocatedBytes = allocated,
      PeakBytes = peak,
      Runtime = runtime
    };
  }

  private static string[] RunfileArguments(string repo, string workload)
  {
    string runfile = Path.Combine(repo, "benchmarks", "generated", "jaribu-runfile", workload, "run.cs");
    return
    [
      "run",
      runfile,
      "-c",
      "Release",
      "-p:ExperimentalFileBasedProgramEnableTransitiveDirectives=true",
      "--nologo"
    ];
  }

  private static void ReadProbeMarkers(string text, ref long? allocated, ref string? runtime)
  {
    const string allocatedMarker = "BENCH allocated_bytes=";
    int allocatedIndex = text.IndexOf(allocatedMarker, StringComparison.Ordinal);
    if (allocatedIndex >= 0
      && long.TryParse(
        text[(allocatedIndex + allocatedMarker.Length)..].Trim(),
        System.Globalization.NumberStyles.Integer,
        System.Globalization.CultureInfo.InvariantCulture,
        out long bytes))
    {
      allocated = bytes;
    }

    const string runtimeMarker = "BENCH runtime=";
    int runtimeIndex = text.IndexOf(runtimeMarker, StringComparison.Ordinal);
    if (runtimeIndex >= 0)
    {
      string value = text[(runtimeIndex + runtimeMarker.Length)..].Trim();
      if (value.Length > 0)
      {
        runtime = value;
      }
    }
  }

  private static double? Earlier(double? left, double? right)
  {
    if (left is null)
    {
      return right;
    }

    if (right is null)
    {
      return left;
    }

    return left.Value <= right.Value ? left : right;
  }

  private static void TryDelete(string path)
  {
    if (File.Exists(path))
    {
      File.Delete(path);
    }
  }

  private static bool SawFirst(CommandOutput commandOutput, string? signal)
  {
    if (signal is not null && File.Exists(signal))
    {
      return true;
    }

    foreach (OutputLine outputLine in commandOutput.OutputLines)
    {
      if (outputLine.Text.Contains("BENCH first", StringComparison.Ordinal))
      {
        return true;
      }
    }

    return false;
  }

  private static Task<CommandOutput> RunAsync(
    string repo,
    IReadOnlyList<string> arguments,
    string? token,
    string? signal,
    string? allocation,
    TimeSpan limit,
    CancellationToken cancellationToken)
  {
    DotNetBuilder dotNetBuilder = DotNet.Builder()
      .WithArguments([.. arguments])
      .WithWorkingDirectory(repo)
      .WithNoValidation()
      .WithTimeout(limit)
      .WithEnvironmentVariable("DOTNET_NOLOGO", "1")
      .WithEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT", string.Empty)
      .WithEnvironmentVariable("DOTNET_CLI_TELEMETRY_OPTOUT", "1");
    if (token is not null)
    {
      dotNetBuilder = dotNetBuilder.WithEnvironmentVariable("JARIBU_BENCH_TOKEN", token);
    }

    if (signal is not null)
    {
      dotNetBuilder = dotNetBuilder.WithEnvironmentVariable("JARIBU_BENCH_SIGNAL", signal);
    }

    if (allocation is not null)
    {
      dotNetBuilder = dotNetBuilder.WithEnvironmentVariable("JARIBU_BENCH_ALLOC", allocation);
    }

    return dotNetBuilder.CaptureAsync(cancellationToken);
  }

  private static string Failure(string host, string workload, string phase, CommandOutput commandOutput)
  {
    string[] lines = commandOutput.GetLines();
    int start = Math.Max(0, lines.Length - 40);
    StringBuilder stringBuilder = new();
    stringBuilder.Append(host);
    stringBuilder.Append(' ');
    stringBuilder.Append(workload);
    stringBuilder.Append(' ');
    stringBuilder.Append(phase);
    stringBuilder.Append(" failed (exit ");
    stringBuilder.Append(commandOutput.ExitCode);
    stringBuilder.AppendLine(").");
    for (int index = start; index < lines.Length; index++)
    {
      stringBuilder.AppendLine(lines[index]);
    }

    return stringBuilder.ToString();
  }
}
