#region Purpose
// Jaribu's named benchmarks for the shared `dev benchmark` contract (kanban task 063).
#endregion
#region Design
// Each name is one in-process workload of benchmarks/jaribu/in-process.
// ReportedMetricBenchmark builds that project once per side and reads `ns=`,
// nanoseconds per test. The workload id is the `--metric` argument.
//
// `--base` must be the commit that added `--metric`, or a later commit. An
// earlier tree builds only when generated sources are already present, then
// fails the first sample because it prints no `ns=` line.
#endregion

namespace DevCli;

internal static partial class DevBenchmarks
{
  private const string InProcessProject = "benchmarks/jaribu/in-process/jaribu-in-process.csproj";

  private const string InProcessAssembly = "jaribu-in-process";

  static partial void AddRepoBenchmarks(List<IDevBenchmark> benchmarks)
  {
    foreach (WorkloadSpec workloadSpec in WorkloadCatalog.All)
    {
      string cases = workloadSpec.Cases.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
      string description = workloadSpec.Kind switch
      {
        WorkloadKind.Startup => "TestRunner.RunTestsAsync of one trivial test",
        WorkloadKind.Volume => $"run of {cases} trivial tests in one class",
        WorkloadKind.Parameterized => $"run of {cases} parameterized cases",
        WorkloadKind.Async => $"run of {cases} tests that await Task.Yield",
        WorkloadKind.Fixtures => FormattableString.Invariant($"run of {cases} fixture tests across {workloadSpec.Classes} classes"),
        _ => throw new InvalidOperationException("Unknown workload kind " + workloadSpec.Kind)
      };
      Add(benchmarks, workloadSpec.Id, $"In-process {description}, nanoseconds per test");
    }
  }

  private static void Add(List<IDevBenchmark> benchmarks, string name, string description)
  {
    benchmarks.Add
    (
      new ReportedMetricBenchmark
      (
        name: name,
        description: description,
        unit: "ns",
        path: InProcessProject,
        assemblyName: InProcessAssembly,
        metricKey: "ns",
        arguments: ["--metric", name]
      )
    );
  }
}
