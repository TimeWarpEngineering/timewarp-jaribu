#region Purpose
// Jaribu's named benchmarks for the shared `dev benchmark` contract (kanban task 063).
#endregion
#region Design
// Each name is one in-process workload of benchmarks/jaribu/in-process.
// ReportedMetricBenchmark builds that project once per side and reads `ns=`,
// nanoseconds per test. The workload id is the `--metric` argument.
//
// `dev framework-compare` still writes the cross-framework table. That table
// ranks Jaribu against Fixie, TUnit, and xUnit, which is not a base-versus-head
// cost, so those hosts are not names in this list. The command does not read
// or write a stored number.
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
    Add(benchmarks, "startup", "In-process TestRunner.RunTestsAsync of one trivial test, nanoseconds per test");
    Add(benchmarks, "volume-1k", "In-process run of 1,000 trivial tests in one class, nanoseconds per test");
    Add(benchmarks, "volume-10k", "In-process run of 10,000 trivial tests in one class, nanoseconds per test");
    Add(benchmarks, "parameterized", "In-process run of 5,000 parameterized cases, nanoseconds per test");
    Add(benchmarks, "async-1k", "In-process run of 1,000 tests that await Task.Yield, nanoseconds per test");
    Add(benchmarks, "fixtures", "In-process run of 1,000 fixture tests across 100 classes, nanoseconds per test");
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
