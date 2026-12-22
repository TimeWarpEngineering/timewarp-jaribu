namespace TimeWarp.Jaribu;

#region Purpose
// Ranks tautology findings worst first and prints one line per test.
#endregion

public static class TautologyReport
{
  public static IReadOnlyList<TautologyFinding> Rank(IReadOnlyList<TautologyFinding> findings)
  {
    ArgumentNullException.ThrowIfNull(findings);
    return
    [
      .. findings
        .OrderByDescending(tautologyFinding => tautologyFinding.Violation)
        .ThenBy(tautologyFinding => tautologyFinding.KillsPerSecond)
        .ThenByDescending(tautologyFinding => tautologyFinding.Seconds)
        .ThenBy(tautologyFinding => tautologyFinding.TestId, StringComparer.Ordinal)
    ];
  }

  public static string Format([global::TimeWarp.Jaribu.TypeStemIdentifier("Shipped name")] TautologyFinding finding)
  {
    ArgumentNullException.ThrowIfNull(finding);
    string kills = double.IsPositiveInfinity(finding.KillsPerSecond)
      ? "inf"
      : finding.KillsPerSecond.ToString("F2", CultureInfo.InvariantCulture);
    string seconds = finding.Seconds.ToString("F3", CultureInfo.InvariantCulture);
    return string.Join(
      " | ",
      finding.TestId,
      finding.Rule,
      finding.Reason,
      finding.Location,
      "covered=" + finding.Covered.ToString(CultureInfo.InvariantCulture),
      "proven=" + finding.Proven.ToString(CultureInfo.InvariantCulture),
      "time=" + seconds + "s",
      "kills/s=" + kills);
  }

  public static void Write(ITerminal terminal, IReadOnlyList<TautologyFinding> findings)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    ArgumentNullException.ThrowIfNull(findings);
    if (findings.Count == 0)
    {
      return;
    }

    terminal.WriteLine(string.Empty);
    terminal.WriteLine("Tautology report (worst first)");
    foreach (TautologyFinding tautologyFinding in Rank(findings))
    {
      terminal.WriteLine(Format(tautologyFinding));
    }
  }
}
