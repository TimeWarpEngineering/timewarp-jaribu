#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Child process whose entry run reads JARIBU_FILTER_TAG and JARIBU_EXCLUDE_TAG.
#endregion

#region Design
// The parent test sets the variables and reads this process's report.
// There is no class tag, so a method include filter does not skip the class.
// A method tagged both smoke and slow is the include-then-exclude case.
#endregion

using TimeWarp.Jaribu;

TestRunner.RegisterTests<TagFilterProbe>();
return await TestRunner.RunAllTests(TestRunOptions.FromArgs(args));

public class TagFilterProbe
{
  public static async Task Untagged()
  {
    await Task.CompletedTask;
  }

  [TestTag("Keep")]
  [TestTag("ci")]
  public static async Task Keep()
  {
    await Task.CompletedTask;
  }

  [TestTag("slow")]
  public static async Task Slow()
  {
    await Task.CompletedTask;
  }

  [TestTag("smoke")]
  public static async Task Smoke()
  {
    await Task.CompletedTask;
  }

  [TestTag("smoke")]
  [TestTag("slow")]
  public static async Task SmokeSlow()
  {
    await Task.CompletedTask;
  }
}
