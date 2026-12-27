#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:include ../test-runner.helpers.cs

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
  static class MultiClassHelper
  {
    public static async Task<RunnerCollectingSink> RunAllRegisteredAsync(TestRunOptions? testRunOptions = null)
    {
      RunnerCollectingSink runnerCollectingSink = new();

      foreach (Type type in TestRunner.RegisteredTestClasses.ToArray())
      {
        await TestRunner.RunTestsAsync(type, runnerCollectingSink, testRunOptions);
      }

      return runnerCollectingSink;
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
      await RunnerTestHelper.WithIsolatedRegistryAsync(async () =>
      {
        TestRunner.RegisterTests<SampleTestClassA>();

        RunnerCollectingSink runnerCollectingSink = await MultiClassHelper.RunAllRegisteredAsync();

        runnerCollectingSink.ClassStats.Count.ShouldBe(1);
        runnerCollectingSink.ClassStats[0].ClassName.ShouldBe("SampleTestClassA");
      });
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RegisterTests))]
    public static async Task MultipleClasses_Should_RegisterAll()
    {
      await RunnerTestHelper.WithIsolatedRegistryAsync(async () =>
      {
        TestRunner.RegisterTests<SampleTestClassA>();
        TestRunner.RegisterTests<SampleTestClassB>();

        RunnerCollectingSink runnerCollectingSink = await MultiClassHelper.RunAllRegisteredAsync();

        runnerCollectingSink.ClassStats.Count.ShouldBe(2);
      });
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RegisterTests))]
    public static async Task DuplicateRegistration_Should_BeIgnored()
    {
      await RunnerTestHelper.WithIsolatedRegistryAsync(async () =>
      {
        TestRunner.RegisterTests<SampleTestClassA>();
        TestRunner.RegisterTests(TestRunner.RegisteredTestClasses.Single());

        RunnerCollectingSink runnerCollectingSink = await MultiClassHelper.RunAllRegisteredAsync();

        runnerCollectingSink.ClassStats.Count.ShouldBe(1);
      });
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RegisterTests))]
    public static async Task NullType_Should_ThrowAndRestoreRegistrations()
    {
      IReadOnlyList<Type> saved = TestRunner.RegisteredTestClasses;
      await Should.ThrowAsync<ArgumentNullException>(() => RunnerTestHelper.WithIsolatedRegistryAsync(() =>
      {
        TestRunner.RegisterTests<SampleTestClassA>();
        TestRunner.RegisterTests(null!);
        return Task.CompletedTask;
      }));

      TestRunner.RegisteredTestClasses.ShouldBe(saved);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.ClearRegisteredTests))]
    public static async Task ClearRegistered_Should_RemoveAll()
    {
      await RunnerTestHelper.WithIsolatedRegistryAsync(async () =>
      {
        TestRunner.RegisterTests<SampleTestClassA>();
        TestRunner.RegisterTests<SampleTestClassB>();
        TestRunner.ClearRegisteredTests();

        RunnerCollectingSink runnerCollectingSink = await MultiClassHelper.RunAllRegisteredAsync();

        runnerCollectingSink.ClassStats.Count.ShouldBe(0);
        runnerCollectingSink.Results.Count.ShouldBe(0);
      });
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunAllTests))]
    public static async Task AllPassing_Should_ReturnExitCodeZero()
    {
      await RunnerTestHelper.WithIsolatedRegistryAsync(async () =>
      {
        TestRunner.RegisterTests<SampleTestClassA>();

        int exitCode = await TestRunner.RunAllTests();

        exitCode.ShouldBe(0);
      });
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task MultipleClasses_Should_AggregateStatsCorrectly()
    {
      await RunnerTestHelper.WithIsolatedRegistryAsync(async () =>
      {
        TestRunner.RegisterTests<SampleTestClassA>();
        TestRunner.RegisterTests<SampleTestClassB>();

        RunnerCollectingSink runnerCollectingSink = await MultiClassHelper.RunAllRegisteredAsync();

        int expectedTotal = runnerCollectingSink.ClassStats.Sum(testRunStats => testRunStats.TotalTests);
        int expectedPassed = runnerCollectingSink.ClassStats.Sum(testRunStats => testRunStats.PassedCount);

        expectedTotal.ShouldBeGreaterThan(0);
        expectedPassed.ShouldBe(expectedTotal);
        runnerCollectingSink.ClassStats.All(testRunStats => testRunStats.Success).ShouldBeTrue();
      });
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RegisteredTestClasses))]
    public static async Task EmptyRegistration_Should_HandleGracefully()
    {
      await RunnerTestHelper.WithIsolatedRegistryAsync(async () =>
      {
        RunnerCollectingSink runnerCollectingSink = await MultiClassHelper.RunAllRegisteredAsync();

        runnerCollectingSink.ClassStats.Count.ShouldBe(0);
        runnerCollectingSink.Results.Count.ShouldBe(0);
      });
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task FilterTag_Should_IncludeMatchingClasses()
    {
      await RunnerTestHelper.WithIsolatedRegistryAsync(async () =>
      {
        TestRunner.RegisterTests<SampleTestClassA>();
        TestRunner.RegisterTests<TaggedSampleTestClass>();
        MismatchedSampleTestClass.Runs = 0;
        TestRunner.RegisterTests<MismatchedSampleTestClass>();

        RunnerCollectingSink runnerCollectingSink = await MultiClassHelper.RunAllRegisteredAsync(new TestRunOptions { IncludeTags = ["Integration"] });

        runnerCollectingSink.ClassStats.Single(testRunStats => testRunStats.ClassName == nameof(SampleTestClassA)).PassedCount.ShouldBe(2);
        runnerCollectingSink.ClassStats.Single(testRunStats => testRunStats.ClassName == nameof(TaggedSampleTestClass)).PassedCount.ShouldBe(1);
        MismatchedSampleTestClass.Runs.ShouldBe(0);
      });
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
