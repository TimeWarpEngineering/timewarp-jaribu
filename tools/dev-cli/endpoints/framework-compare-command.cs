#region Purpose
// Writes the cross-framework ranking (Jaribu, TimeWarp.Fixie, TUnit, xUnit).
#endregion

#region Design
// This is not `dev benchmark`. The shared DevCli group owns that route and
// compares one named cost at a base ref and at the working tree. A ranking
// across frameworks is a different question, so it stays a separate command.
// Options filter measurement only. The generator still emits every workload so the
// in-process project, which compiles the whole Jaribu tree, stays consistent.
// The report is a local snapshot. Nothing reads a stored number.
#endregion

namespace DevCli.Commands;

[NuruRoute("framework-compare", Description = "Compare Jaribu, TimeWarp.Fixie, TUnit, and xUnit and write a local report")]
[NuruRouteExample("framework-compare", Description = "Every host and workload, three warm launches")]
[NuruRouteExample("framework-compare --runs 3 --workloads startup --hosts jaribu-runfile")]
[NuruRouteExample("framework-compare --skip-in-process")]
internal sealed class FrameworkCompareCommand : ICommand<Unit>
{
  [Option("runs", Description = "Warm launches after the cold one. Values below 1 use 3.")]
  public string Runs { get; set; } = "3";

  [Option("workloads", Description = "Comma-separated workload ids. Default is every workload.")]
  public string? Workloads { get; set; }

  [Option("hosts", Description = "Comma-separated host ids. Default is every host.")]
  public string? Hosts { get; set; }

  [Option("skip-in-process", Description = "Skip the BenchmarkDotNet Jaribu run.")]
  public bool SkipInProcess { get; set; }

  internal sealed class Handler : IRequestHandler<FrameworkCompareCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(FrameworkCompareCommand command, CancellationToken ct)
    {
      string? repo = Git.FindRoot();
      if (repo is null)
      {
        Terminal.WriteErrorLine("Error: could not find repository root.");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      try
      {
        await BenchmarkSuite.RunAsync(
          repo,
          Terminal,
          command.Runs,
          command.Workloads,
          command.Hosts,
          command.SkipInProcess,
          ct);
      }
      catch (InvalidOperationException invalidOperationException)
      {
        Terminal.WriteErrorLine(invalidOperationException.Message);
        Environment.ExitCode = 1;
      }

      return Unit.Value;
    }
  }
}
