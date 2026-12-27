#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Child process that writes one durations file for the writer test.
#endregion

#region Design
// multi registers Alpha and Beta and calls RunAllTests. single runs only Alpha.
// nested runs outer classes whose bodies call the runner again, one after another
// and several at once. The file should contain only the outer rows.
// The parent sets JARIBU_DURATIONS and JARIBU_DURATIONS_PATH.
#endregion

using TimeWarp.Jaribu;

string mode = args.Length == 0 ? "multi" : args[0];
if (mode == "single")
{
  return await TestRunner.RunTests<DurationProbeAlpha>();
}

if (mode == "nested")
{
  TestRunner.RegisterTests<DurationProbeOuter>();
  TestRunner.RegisterTests<DurationProbeLater>();
  return await TestRunner.RunAllTests();
}

if (mode != "multi")
{
  throw new InvalidOperationException("durations probe mode must be multi, single, or nested.");
}

TestRunner.RegisterTests<DurationProbeAlpha>();
TestRunner.RegisterTests<DurationProbeBeta>();
return await TestRunner.RunAllTests();

[TestTag("Suite")]
public class DurationProbeAlpha
{
  [TestTag("Fast")]
  public static async Task Should_Pass()
  {
    await Task.CompletedTask.ConfigureAwait(false);
  }

  [Skip("not this run")]
  public static async Task Should_Skip()
  {
    await Task.CompletedTask.ConfigureAwait(false);
  }

  [Input("one")]
  [Input("two")]
  public static async Task Should_Echo(string value)
  {
    ArgumentNullException.ThrowIfNull(value);
    await Task.CompletedTask.ConfigureAwait(false);
  }
}

public class DurationProbeBeta
{
  public static async Task Should_SkipAtRuntime()
  {
    await Task.CompletedTask.ConfigureAwait(false);
    TestRunner.Skip("missing prerequisite");
  }

  public static async Task Should_AlsoPass()
  {
    await Task.CompletedTask.ConfigureAwait(false);
  }
}

public class DurationProbeOuter
{
  public static async Task Should_RunNested()
  {
    TestRunStats sequentialTestRunStats = await TestRunner
      .RunTestsAsync<DurationProbeNested>(NullSink.Instance)
      .ConfigureAwait(false);
    if (!sequentialTestRunStats.Success)
    {
      throw new InvalidOperationException("The sequential nested durations run failed.");
    }

    Task<TestRunStats>[] runs = new Task<TestRunStats>[8];
    for (int index = 0; index < runs.Length; index++)
    {
      runs[index] = Task.Run
      (
        () => TestRunner.RunTestsAsync<DurationProbeNestedConcurrent>(NullSink.Instance)
      );
    }

    TestRunStats[] stats = await Task.WhenAll(runs).ConfigureAwait(false);
    foreach (TestRunStats statTestRunStats in stats)
    {
      if (!statTestRunStats.Success)
      {
        throw new InvalidOperationException("A concurrent nested durations run failed.");
      }
    }
  }

  public static async Task Should_StillRecord()
  {
    await Task.CompletedTask.ConfigureAwait(false);
  }
}

public class DurationProbeLater
{
  public static async Task Should_RecordTheLaterClass()
  {
    await Task.CompletedTask.ConfigureAwait(false);
  }
}

public class DurationProbeNested
{
  public static async Task Should_NotAppear()
  {
    await Task.CompletedTask.ConfigureAwait(false);
  }
}

public class DurationProbeNestedConcurrent
{
  public static async Task Should_NotAppearConcurrent()
  {
    await Task.CompletedTask.ConfigureAwait(false);
  }
}
