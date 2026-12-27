#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Checks the four static tautology diagnostics against positive and negative fixtures.
#endregion

#region Design
// The analyzer fixture builds with warnings as errors off. The build log is the assertion.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace Tautology_
{
  using TimeWarp.Amuru;

  [TestTag("Core")]
  public class Detector_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Detector_Given_>();

    public static async Task Analyzer_Should_FlagOnlyThePositiveRules()
    {
      string root = FindRepoRoot();
      string project = Path.Combine(
        root,
        "tests",
        "timewarp-jaribu",
        "tautology-analyzer-fixture",
        "tautology-analyzer-fixture.csproj");
      CommandOutput commandOutput = await DotNet.Build()
        .WithProject(project)
        .WithNoIncremental()
        .WithNoLogo()
        .WithWorkingDirectory(root)
        .WithNoValidation()
        .CaptureAsync();

      string text = commandOutput.Combined;
      text.ShouldContain("JARIBU1001");
      text.ShouldContain("JARIBU1002");
      text.ShouldContain("JARIBU1003");
      text.ShouldContain("JARIBU1004");
      text.ShouldContain("Contains_Should_FlagNoAssertion");
      text.ShouldContain("NamespacedEmpty_Should_Flag");
      text.ShouldContain("'Empty_Should_Flag'");
      text.ShouldContain("Test compares 'value' with itself");
      text.ShouldContain("Test compares 'expected' with itself");
      text.ShouldNotContain("negative.cs(");
      text.ShouldNotContain("'Compute_Should_NotFlag'");
      text.ShouldNotContain("'Known_Should_NotFlag'");
      text.ShouldNotContain("'Reassigned_Should_NotFlag'");
      text.ShouldNotContain("'Incremented_Should_NotFlag'");
      text.ShouldNotContain("'Throw_Should_NotFlag'");
      text.ShouldNotContain("'QualifiedKnown_Should_NotFlag'");
      text.ShouldNotContain("'Generic_Should_NotFlag'");
      text.ShouldNotContain("'LoopAssigned_Should_NotFlag'");
      text.ShouldNotContain("Test compares 'claim' with itself");
      text.ShouldNotContain("Test compares 'root' with itself");
      text.ShouldNotContain("Test asserts -42");
      text.ShouldNotContain("Test asserts 17");
      text.ShouldNotContain("Test asserts true");
      await Task.CompletedTask;
    }

    private static string FindRepoRoot()
    {
      DirectoryInfo? directoryInfo = new(Directory.GetCurrentDirectory());
      while (directoryInfo is not null)
      {
        if (File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-jaribu.slnx")))
        {
          return directoryInfo.FullName;
        }

        directoryInfo = directoryInfo.Parent;
      }

      throw new InvalidOperationException(
        $"Repository root not found from '{Directory.GetCurrentDirectory()}'.");
    }
  }
}
