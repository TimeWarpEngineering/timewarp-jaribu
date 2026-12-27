#region Purpose
// One in-process sample of a Jaribu workload, for `dev benchmark run`.
#endregion

#region Design
// The shared runner builds this project and starts it once per sample with
// `--metric <name>`. The line `ns=` is nanoseconds per test. Lower is better.
// The runner owns the base-versus-head verdict, so this process does not compare
// anything and does not read a stored number.
//
// A name that is not one of the six workloads exits 1.
//
// startup and fixtures warm up by a short wall-clock stretch, pause, then warm
// up again, so the timed loop is not the first JIT of RunTestsAsync. The heavier
// rows run once untimed, then time one or two iterations. One volume-10k iteration
// is seconds, so a time warmup would repeat that cost inside every sample.
// startup times 300 runs: one trivial run is far above a microsecond on this
// runtime, and tens of thousands of runs make a single sample take tens of seconds.
// Tiered compilation stays at the process default.
// Iteration counts are per sample, not the shared runner's sample count.
#endregion

namespace Jaribu.InProcess;

internal static class MetricSample
{
  private static readonly TimeSpan PromoteWarmup = TimeSpan.FromMilliseconds(100);

  private static readonly TimeSpan TierInstallPause = TimeSpan.FromMilliseconds(50);

  private static readonly TimeSpan SteadyWarmup = TimeSpan.FromMilliseconds(50);

  internal static async Task<int> RunAsync(string name)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    Work? work = Resolve(name);
    if (work is null)
    {
      await Terminal.Error.WriteLineAsync(
        "Unknown benchmark '" + name + "'. Known: startup, volume-1k, volume-10k, parameterized, async-1k, fixtures.")
        .ConfigureAwait(false);
      return 1;
    }

    if (work.TimedWarmup)
    {
      await WarmupAsync(work.InvokeAsync, PromoteWarmup).ConfigureAwait(false);
      await Task.Delay(TierInstallPause).ConfigureAwait(false);
      await WarmupAsync(work.InvokeAsync, SteadyWarmup).ConfigureAwait(false);
    }
    else
    {
      await work.InvokeAsync().ConfigureAwait(false);
    }

    long started = Stopwatch.GetTimestamp();
    for (int index = 0; index < work.Iterations; index++)
    {
      await work.InvokeAsync().ConfigureAwait(false);
    }

    long elapsed = Stopwatch.GetTimestamp() - started;
    double nanosecondsPerTest = elapsed * (1_000_000_000d / Stopwatch.Frequency) / (work.Iterations * (double)work.Cases);
    await Terminal.WriteLineAsync("ns=" + nanosecondsPerTest.ToString("G17", CultureInfo.InvariantCulture)).ConfigureAwait(false);
    return 0;
  }

  private static Work? Resolve(string name) => name switch
  {
    "startup" => new Work(JaribuRunnerBench.StartupAsync, cases: 1, iterations: 300, timedWarmup: true),
    "volume-1k" => new Work(JaribuRunnerBench.Volume1KAsync, cases: 1_000, iterations: 2, timedWarmup: false),
    "volume-10k" => new Work(JaribuRunnerBench.Volume10KAsync, cases: 10_000, iterations: 1, timedWarmup: false),
    "parameterized" => new Work(JaribuRunnerBench.ParameterizedAsync, cases: 5_000, iterations: 2, timedWarmup: false),
    "async-1k" => new Work(JaribuRunnerBench.Async1KAsync, cases: 1_000, iterations: 2, timedWarmup: false),
    "fixtures" => new Work(JaribuRunnerBench.FixturesAsync, cases: 1_000, iterations: 100, timedWarmup: true),
    _ => null
  };

  private static async Task WarmupAsync(Func<Task> invokeAsync, TimeSpan duration)
  {
    long ticks = (long)(duration.TotalSeconds * Stopwatch.Frequency);
    long started = Stopwatch.GetTimestamp();
    while (Stopwatch.GetTimestamp() - started < ticks)
    {
      await invokeAsync().ConfigureAwait(false);
    }
  }

  private sealed class Work
  {
    public Work(Func<Task> invokeAsync, int cases, int iterations, bool timedWarmup)
    {
      InvokeAsync = invokeAsync;
      Cases = cases;
      Iterations = iterations;
      TimedWarmup = timedWarmup;
    }

    public Func<Task> InvokeAsync { get; }

    public int Cases { get; }

    public int Iterations { get; }

    public bool TimedWarmup { get; }
  }
}
