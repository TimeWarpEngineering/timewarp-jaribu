#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Tests for the RegisterTests/RunAllTests multi-class registration API
#endregion

#region Design
// Naming convention: SUT_Action_Given_Should_Result
// - Namespace = SUT (TestRunner_)
// - Class = Action + Given (MultiClassRegistration_Given_)
// - Method = Given condition + Should + Result
// Full test name: TestRunner_.MultiClassRegistration_Given_.SingleClass_Should_RegisterOne
//
// RunAllTestsCore and JaribuTestFramework snapshot RegisteredTestClasses before they iterate.
// This class registers with ModuleInitializer. Each test swaps the live list and restores it,
// so ClearRegisteredTests cannot drop later classes from that snapshot.
// SampleTestClass* fixtures are not ModuleInitializer-registered.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  sealed class MultiClassCollectingSink : ITestResultSink
  {
    public List<TestRunStats> ClassStats { get; } = [];
    public List<TestNodeInfo> AllResults { get; } = [];

    public Task OnTestDiscoveredAsync(TestNodeInfo node) => Task.CompletedTask;
    public Task OnTestStartedAsync(TestNodeInfo node) => Task.CompletedTask;

    public Task OnTestCompletedAsync(TestNodeInfo node)
    {
      AllResults.Add(node);
      return Task.CompletedTask;
    }

    public Task OnRunStartedAsync(string className, string? filterTag = null) => Task.CompletedTask;

    public Task OnRunCompletedAsync(TestRunStats stats, IReadOnlyList<TestNodeInfo> results)
    {
      ClassStats.Add(stats);
      return Task.CompletedTask;
    }
  }

  static class MultiClassHelper
  {
    public static async Task<MultiClassCollectingSink> RunAllRegisteredAsync(TestRunOptions? testRunOptions = null)
    {
      MultiClassCollectingSink multiClassCollectingSink = new();

      foreach (Type type in TestRunner.RegisteredTestClasses.ToArray())
      {
        await TestRunner.RunTestsAsync(type, multiClassCollectingSink, testRunOptions);
      }

      return multiClassCollectingSink;
    }
  }

  [TestTag("Api")]
  public class MultiClassRegistration_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<MultiClassRegistration_Given_>();

    [Proves(typeof(TestRunner), nameof(TestRunner.RegisterTests))]
    public static async Task SingleClass_Should_RegisterOne()
    {
      await WithIsolatedRegistryAsync(async () =>
      {
        TestRunner.RegisterTests<SampleTestClassA>();

        MultiClassCollectingSink multiClassCollectingSink = await MultiClassHelper.RunAllRegisteredAsync();

        multiClassCollectingSink.ClassStats.Count.ShouldBe(1);
        multiClassCollectingSink.ClassStats[0].ClassName.ShouldBe("SampleTestClassA");
      });
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RegisterTests))]
    public static async Task MultipleClasses_Should_RegisterAll()
    {
      await WithIsolatedRegistryAsync(async () =>
      {
        TestRunner.RegisterTests<SampleTestClassA>();
        TestRunner.RegisterTests<SampleTestClassB>();

        MultiClassCollectingSink multiClassCollectingSink = await MultiClassHelper.RunAllRegisteredAsync();

        multiClassCollectingSink.ClassStats.Count.ShouldBe(2);
      });
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RegisterTests))]
    public static async Task DuplicateRegistration_Should_BeIgnored()
    {
      await WithIsolatedRegistryAsync(async () =>
      {
        TestRunner.RegisterTests<SampleTestClassA>();
        TestRunner.RegisterTests<SampleTestClassA>();

        MultiClassCollectingSink multiClassCollectingSink = await MultiClassHelper.RunAllRegisteredAsync();

        multiClassCollectingSink.ClassStats.Count.ShouldBe(1);
      });
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.ClearRegisteredTests))]
    public static async Task ClearRegistered_Should_RemoveAll()
    {
      await WithIsolatedRegistryAsync(async () =>
      {
        TestRunner.RegisterTests<SampleTestClassA>();
        TestRunner.RegisterTests<SampleTestClassB>();
        TestRunner.ClearRegisteredTests();

        MultiClassCollectingSink multiClassCollectingSink = await MultiClassHelper.RunAllRegisteredAsync();

        multiClassCollectingSink.ClassStats.Count.ShouldBe(0);
        multiClassCollectingSink.AllResults.Count.ShouldBe(0);
      });
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunAllTests))]
    public static async Task AllPassing_Should_ReturnExitCodeZero()
    {
      await WithIsolatedRegistryAsync(async () =>
      {
        TestRunner.RegisterTests<SampleTestClassA>();

        int exitCode = await TestRunner.RunAllTests();

        exitCode.ShouldBe(0);
      });
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task MultipleClasses_Should_AggregateStatsCorrectly()
    {
      await WithIsolatedRegistryAsync(async () =>
      {
        TestRunner.RegisterTests<SampleTestClassA>();
        TestRunner.RegisterTests<SampleTestClassB>();

        MultiClassCollectingSink multiClassCollectingSink = await MultiClassHelper.RunAllRegisteredAsync();

        int expectedTotal = multiClassCollectingSink.ClassStats.Sum(testRunStats => testRunStats.TotalTests);
        int expectedPassed = multiClassCollectingSink.ClassStats.Sum(testRunStats => testRunStats.PassedCount);

        expectedTotal.ShouldBeGreaterThan(0);
        expectedPassed.ShouldBe(expectedTotal);
        multiClassCollectingSink.ClassStats.All(testRunStats => testRunStats.Success).ShouldBeTrue();
      });
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RegisteredTestClasses))]
    public static async Task EmptyRegistration_Should_HandleGracefully()
    {
      await WithIsolatedRegistryAsync(async () =>
      {
        MultiClassCollectingSink multiClassCollectingSink = await MultiClassHelper.RunAllRegisteredAsync();

        multiClassCollectingSink.ClassStats.Count.ShouldBe(0);
        multiClassCollectingSink.AllResults.Count.ShouldBe(0);
      });
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task FilterTag_Should_IncludeMatchingClasses()
    {
      await WithIsolatedRegistryAsync(async () =>
      {
        TestRunner.RegisterTests<SampleTestClassA>();
        TestRunner.RegisterTests<TaggedSampleTestClass>();
        MismatchedSampleTestClass.Runs = 0;
        TestRunner.RegisterTests<MismatchedSampleTestClass>();

        MultiClassCollectingSink multiClassCollectingSink = await MultiClassHelper.RunAllRegisteredAsync(new TestRunOptions { IncludeTags = ["Integration"] });

        multiClassCollectingSink.ClassStats.Single(testRunStats => testRunStats.ClassName == nameof(SampleTestClassA)).PassedCount.ShouldBe(2);
        multiClassCollectingSink.ClassStats.Single(testRunStats => testRunStats.ClassName == nameof(TaggedSampleTestClass)).PassedCount.ShouldBe(1);
        MismatchedSampleTestClass.Runs.ShouldBe(0);
      });
    }

    private static async Task WithIsolatedRegistryAsync(Func<Task> body)
    {
      Type[] saved = [.. TestRunner.RegisteredTestClasses];
      try
      {
        TestRunner.ClearRegisteredTests();
        await body();
      }
      finally
      {
        TestRunner.ClearRegisteredTests();
        System.Reflection.MethodInfo methodInfo = typeof(TestRunner).GetMethod(nameof(TestRunner.RegisterTests))!;
        foreach (Type type in saved)
        {
          methodInfo.MakeGenericMethod(type).Invoke(null, null);
        }
      }
    }
  }

  public class SampleTestClassA
  {
    public static async Task TestOne()
    {
      await Task.Delay(1);
    }

    public static async Task TestTwo()
    {
      await Task.Delay(1);
    }
  }

  public class SampleTestClassB
  {
    public static async Task TestThree()
    {
      await Task.Delay(1);
    }
  }

  [TestTag("Integration")]
  public class TaggedSampleTestClass
  {
    public static async Task IntegrationTest()
    {
      await Task.Delay(1);
    }
  }

  [TestTag("Unit")]
  public class MismatchedSampleTestClass
  {
    public static int Runs;

    public static Task UnitTest()
    {
      Runs++;
      return Task.CompletedTask;
    }
  }
}
