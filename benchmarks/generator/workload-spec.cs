#region Purpose
// Names the six benchmark workloads and their case counts.
#endregion

internal sealed record WorkloadSpec(
  string Id,
  string ClassName,
  string Kind,
  int Classes,
  int MethodsPerClass,
  int Inputs,
  int Iterations,
  bool TimedWarmup)
{
  internal int CasesPerClass => MethodsPerClass * Math.Max(1, Inputs);

  internal int Cases => Classes * CasesPerClass;
}

internal static class WorkloadKind
{
  internal const string Startup = "startup";
  internal const string Volume = "volume";
  internal const string Parameterized = "parameterized";
  internal const string Async = "async";
  internal const string Fixtures = "fixtures";
}

internal static class WorkloadCatalog
{
  internal static readonly WorkloadSpec[] All =
  [
    new("startup", "StartupTests", WorkloadKind.Startup, 1, 1, 0, 300, TimedWarmup: true),
    new("volume-1k", "Volume1KTests", WorkloadKind.Volume, 1, 1_000, 0, 2, TimedWarmup: false),
    new("volume-10k", "Volume10KTests", WorkloadKind.Volume, 1, 10_000, 0, 1, TimedWarmup: false),
    new("parameterized", "ParameterizedTests", WorkloadKind.Parameterized, 1, 100, 50, 2, TimedWarmup: false),
    new("async-1k", "Async1KTests", WorkloadKind.Async, 1, 1_000, 0, 2, TimedWarmup: false),
    new("fixtures", "FixtureClass", WorkloadKind.Fixtures, 100, 10, 0, 100, TimedWarmup: true)
  ];
}
