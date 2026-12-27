#region Purpose
// Keep the audit-required route and report that this repository has no samples.
#endregion

namespace DevCli.Commands;

[NuruRoute("verify-samples", Description = "Report sample availability")]
internal sealed class VerifySamplesCommand : ICommand<Unit>
{
  internal sealed class Handler : IRequestHandler<VerifySamplesCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public ValueTask<Unit> Handle(VerifySamplesCommand command, CancellationToken ct)
    {
      _ = command;
      ct.ThrowIfCancellationRequested();

      Terminal.WriteErrorLine("verify-samples: no samples are configured in this repository.");
      Environment.ExitCode = 1;
      return ValueTask.FromResult(Unit.Value);
    }
  }
}
