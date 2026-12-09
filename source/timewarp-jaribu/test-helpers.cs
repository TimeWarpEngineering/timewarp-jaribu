namespace TimeWarp.Jaribu;

#region Purpose
// Formats test names for terminal output.
#endregion

#region Design
// Spaces go before capitals in the method name only. Text from the first
// '(' onward is the argument list and stays as written, so Method(Foo, Bar)
// does not gain a space before each capital inside the parentheses.
#endregion

public static partial class TestHelpers
{
  public static string FormatTestName(string name)
  {
    ArgumentNullException.ThrowIfNull(name);
    int split = name.IndexOf('(', StringComparison.Ordinal);
    if (split < 0)
    {
      return SpacePascalCase(name);
    }

    return string.Concat(SpacePascalCase(name[..split]), name[split..]);
  }

  public static void TestPassed(ITerminal terminal)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    terminal.WriteLine("  ✓ PASSED");
  }

  public static void TestFailed(ITerminal terminal, string reason)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    terminal.WriteLine($"  ✗ FAILED: {reason}");
  }

  public static void TestSkipped(ITerminal terminal, string reason)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    terminal.WriteLine($"  ⚠ SKIPPED: {reason}");
  }

  private static string SpacePascalCase(string name) =>
    PascalCaseRegex().Replace(name, " $1").Trim();

  [GeneratedRegex("([A-Z])")]
  private static partial Regex PascalCaseRegex();
}
