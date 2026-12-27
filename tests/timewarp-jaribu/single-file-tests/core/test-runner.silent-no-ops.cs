#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:include test-runner.silent-no-ops.filters.cs

#region Purpose
// Near-miss signatures, empty runs, hook validation, class names, and registration snapshots.
#endregion

#region Design
// Fixtures are not ModuleInitializer-registered. The suite restores RegisteredTestClasses
// after it mutates the list. Near-miss return types warn by default and fail when
// strictSignatures is set. Ordinary void stays silent. allowEmpty opts out of the
// empty-run failure only when no tag filter is resolved. A tag filter that
// executes no test still fails, including when no classes are registered.
// why: task 044, task 075
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  using System.Reflection;

  sealed class SilentNoOpsCollectingSink : ITestResultSink
  {
    public List<TestNodeInfo> Results { get; } = [];

    public Task OnTestDiscoveredAsync(TestNodeInfo node) => Task.CompletedTask;
    public Task OnTestStartedAsync(TestNodeInfo node) => Task.CompletedTask;

    public Task OnTestCompletedAsync(TestNodeInfo node)
    {
      Results.Add(node);
      return Task.CompletedTask;
    }

    public Task OnRunStartedAsync(string className, string? filterTag = null) => Task.CompletedTask;
    public Task OnRunCompletedAsync(TestRunStats stats, IReadOnlyList<TestNodeInfo> results) => Task.CompletedTask;
  }

  [TestTag("Jaribu")]
  public partial class SilentNoOps_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<SilentNoOps_Given_>();

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task NearMiss_Should_WarnAndStillPass()
    {
      SilentNoOpsCollectingSink silentNoOpsCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<NearMissBesideRealFixture>(silentNoOpsCollectingSink);

      testRunStats.Success.ShouldBeTrue();
      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.TotalTests.ShouldBe(1);
      ShouldWarn(testRunStats, nameof(NearMissBesideRealFixture.ReturnsTaskOfInt));
      ShouldWarn(testRunStats, nameof(NearMissBesideRealFixture.ReturnsValueTask));
      ShouldWarn(testRunStats, nameof(NearMissBesideRealFixture.ReturnsValueTaskOfInt));
      ShouldWarn(testRunStats, nameof(NearMissBesideRealFixture.AsyncVoidMethod));
      ShouldWarn(testRunStats, nameof(NearMissBesideRealFixture.OpenGeneric));
      ShouldNotWarn(testRunStats, nameof(NearMissBesideRealFixture.OrdinaryVoid));
      ShouldNotWarn(testRunStats, nameof(NearMissBesideRealFixture.Real));
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task NearMiss_Should_FailWhenStrict()
    {
      SilentNoOpsCollectingSink silentNoOpsCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<NearMissBesideRealFixture>(
        silentNoOpsCollectingSink,
        new TestRunOptions { StrictSignatures = true });

      testRunStats.Success.ShouldBeFalse();
      testRunStats.PassedCount.ShouldBe(1);
      silentNoOpsCollectingSink.Results.Count(testNodeInfo => testNodeInfo.State == TestNodeState.Error).ShouldBe(5);
      silentNoOpsCollectingSink.Results.ShouldContain(testNodeInfo => testNodeInfo.DisplayName == nameof(NearMissBesideRealFixture.ReturnsValueTask));
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task OnlyNearMiss_Should_FailAsEmptyUnlessAllowEmpty()
    {
      SilentNoOpsCollectingSink currentSilentNoOpsCollectingSink = new();
      TestRunStats currentTestRunStats = await TestRunner.RunTestsAsync<OnlyNearMissFixture>(currentSilentNoOpsCollectingSink);

      currentTestRunStats.Success.ShouldBeFalse();
      currentSilentNoOpsCollectingSink.Results.Single().DisplayName.ShouldBe("NoTests");
      ShouldWarn(currentTestRunStats, nameof(OnlyNearMissFixture.ReturnsTaskOfInt));

      SilentNoOpsCollectingSink allowedSilentNoOpsCollectingSink = new();
      TestRunStats allowedStatsTestRunStats = await TestRunner.RunTestsAsync<OnlyNearMissFixture>(
        allowedSilentNoOpsCollectingSink,
        new TestRunOptions { AllowEmpty = true });
      allowedStatsTestRunStats.Success.ShouldBeTrue();
      allowedStatsTestRunStats.TotalTests.ShouldBe(0);
      allowedSilentNoOpsCollectingSink.Results.ShouldBeEmpty();
      ShouldWarn(allowedStatsTestRunStats, nameof(OnlyNearMissFixture.ReturnsTaskOfInt));

      SilentNoOpsCollectingSink strictSilentNoOpsCollectingSink = new();
      TestRunStats strictStatsTestRunStats = await TestRunner.RunTestsAsync<OnlyNearMissFixture>(
        strictSilentNoOpsCollectingSink,
        new TestRunOptions { StrictSignatures = true, AllowEmpty = true });
      strictStatsTestRunStats.Success.ShouldBeFalse();
      strictSilentNoOpsCollectingSink.Results.Single().State.ShouldBe(TestNodeState.Error);
      strictSilentNoOpsCollectingSink.Results.Single().DisplayName.ShouldBe(nameof(OnlyNearMissFixture.ReturnsTaskOfInt));
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunSingleTestAsync))]
    public static async Task BadSetup_Should_FailClassWithoutRunningBody()
    {
      BadSetupFixture.Reset();
      SilentNoOpsCollectingSink silentNoOpsCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<BadSetupFixture>(silentNoOpsCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      testRunStats.FailedCount.ShouldBe(1);
      BadSetupFixture.BodyRuns.ShouldBe(0);
      BadSetupFixture.CleanUpRuns.ShouldBe(0);
      silentNoOpsCollectingSink.Results.Single().State.ShouldBe(TestNodeState.Error);
      silentNoOpsCollectingSink.Results.Single().Exception!.Message.ShouldContain("public static Task");
      silentNoOpsCollectingSink.Results.Single().Exception!.Message.ShouldContain(typeof(BadSetupFixture).FullName!);

      MethodInfo methodInfo = typeof(BadSetupFixture).GetMethod(nameof(BadSetupFixture.Only))!;
      TestNodeInfo testNodeInfo = await TestRunner.RunSingleTestAsync(typeof(BadSetupFixture), methodInfo);
      testNodeInfo.State.ShouldBe(TestNodeState.Error);
      BadSetupFixture.BodyRuns.ShouldBe(0);
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task EmptyClassBadHook_Should_FailEvenWhenAllowEmpty()
    {
      SilentNoOpsCollectingSink silentNoOpsCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<EmptyBadHookFixture>(silentNoOpsCollectingSink, new TestRunOptions { AllowEmpty = true });

      testRunStats.Success.ShouldBeFalse();
      silentNoOpsCollectingSink.Results.Single().DisplayName.ShouldBe("HookSignature");
      silentNoOpsCollectingSink.Results.Single().State.ShouldBe(TestNodeState.Error);
      silentNoOpsCollectingSink.Results.Single().Exception!.Message.ShouldContain(typeof(EmptyBadHookFixture).FullName!);
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task BadCleanUp_Should_FailClassWithoutRunningBody()
    {
      BadCleanUpFixture.BodyRuns = 0;
      SilentNoOpsCollectingSink silentNoOpsCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<BadCleanUpFixture>(silentNoOpsCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      BadCleanUpFixture.BodyRuns.ShouldBe(0);
      silentNoOpsCollectingSink.Results.Single().Exception!.Message.ShouldContain(typeof(BadCleanUpFixture).FullName!);
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task InheritedHook_Should_NameTheDeclaringType()
    {
      SignatureDerivedHooks.BodyRuns = 0;
      SilentNoOpsCollectingSink silentNoOpsCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<SignatureDerivedHooks>(silentNoOpsCollectingSink);

      testRunStats.Success.ShouldBeFalse();
      SignatureDerivedHooks.BodyRuns.ShouldBe(0);
      string message = silentNoOpsCollectingSink.Results.Single().Exception!.Message;
      message.ShouldContain(typeof(SignatureBaseHooks).FullName!);
      message.ShouldNotContain(typeof(SignatureDerivedHooks).FullName!);
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task MethodFilter_Should_NotTreatAFilteredClassAsEmpty()
    {
      SilentNoOpsCollectingSink silentNoOpsCollectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync<FilterKeepsRealFixture>(
        silentNoOpsCollectingSink,
        new TestRunOptions { MethodNameContains = "missing" });

      testRunStats.Success.ShouldBeTrue();
      testRunStats.TotalTests.ShouldBe(0);
      silentNoOpsCollectingSink.Results.ShouldBeEmpty();
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task ClassName_Should_StripOnlyATrailingTestsSuffix()
    {
      SilentNoOpsCollectingSink widgetSilentNoOpsCollectingSink = new();
      TestRunStats widgetStatsTestRunStats = await TestRunner.RunTestsAsync<WidgetTests>(widgetSilentNoOpsCollectingSink);
      widgetStatsTestRunStats.ClassName.ShouldBe("Widget");

      SilentNoOpsCollectingSink helperSilentNoOpsCollectingSink = new();
      TestRunStats helperStatsTestRunStats = await TestRunner.RunTestsAsync<MyTestsHelper>(helperSilentNoOpsCollectingSink);
      helperStatsTestRunStats.ClassName.ShouldBe(nameof(MyTestsHelper));

      SilentNoOpsCollectingSink doubledSilentNoOpsCollectingSink = new();
      TestRunStats doubledStatsTestRunStats = await TestRunner.RunTestsAsync<TestsTests>(doubledSilentNoOpsCollectingSink);
      doubledStatsTestRunStats.ClassName.ShouldBe("Tests");
      await Task.CompletedTask;
    }

    public static async Task RegisteredClasses_Should_ReturnASnapshot()
    {
      Type[] saved = [.. TestRunner.RegisteredTestClasses];
      try
      {
        IReadOnlyList<Type> snapshot = TestRunner.RegisteredTestClasses;
        int count = snapshot.Count;
        TestRunner.RegisterTests<SnapshotProbe>();

        snapshot.Count.ShouldBe(count);
        TestRunner.RegisteredTestClasses.Count.ShouldBe(count + 1);
        object.ReferenceEquals(snapshot, TestRunner.RegisteredTestClasses).ShouldBeFalse();
        Should.Throw<InvalidCastException>(() => _ = (List<Type>)TestRunner.RegisteredTestClasses);
      }
      finally
      {
        RestoreRegistrations(saved);
      }

      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RegisterTests))]
    public static async Task RunAllTests_Should_FailWhenNothingIsRegistered()
    {
      Type[] saved = [.. TestRunner.RegisteredTestClasses];
      try
      {
        TestRunner.ClearRegisteredTests();
        int emptyExit = await TestRunner.RunAllTests();
        int allowedExit = await TestRunner.RunAllTests(new TestRunOptions { IncludeTags = [""], AllowEmpty = true });
        emptyExit.ShouldBe(1);
        allowedExit.ShouldBe(0);

        TestRunner.RegisterTests<EmptyRegistrationMarker>();
        int classExit = await TestRunner.RunAllTests();
        int classAllowed = await TestRunner.RunAllTests(new TestRunOptions { AllowEmpty = true });
        classExit.ShouldBe(1);
        classAllowed.ShouldBe(0);
      }
      finally
      {
        RestoreRegistrations(saved);
      }
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunAllTests))]
    public static async Task RunAllTests_Should_FailWhenATagFilterExecutesNothing()
    {
      Type[] saved = [.. TestRunner.RegisteredTestClasses];
      try
      {
        TestRunner.ClearRegisteredTests();
        int unregistered = await TestRunner.RunAllTests(new TestRunOptions { IncludeTags = ["macos"], AllowEmpty = true });
        unregistered.ShouldBe(1);

        TestRunner.RegisterTests<TagFilterMissMarker>();
        int missed = await TestRunner.RunAllTests(new TestRunOptions { IncludeTags = ["macos"], AllowEmpty = true });
        missed.ShouldBe(1);

        TestRunner.ClearRegisteredTests();
        TestRunner.RegisterTests<TagFilterHitMarker>();
        int hit = await TestRunner.RunAllTests(new TestRunOptions { IncludeTags = ["macos"], AllowEmpty = true });
        hit.ShouldBe(0);
      }
      finally
      {
        RestoreRegistrations(saved);
      }
    }

    public static async Task ClearCache_Should_BeAbsentFromTheRunner()
    {
      string[] names =
      [
        .. typeof(TestRunner)
          .GetMethods(BindingFlags.Public | BindingFlags.Static)
          .SelectMany(methodInfo => methodInfo.GetParameters())
          .Select(parameterInfo => parameterInfo.Name)
          .OfType<string>()
      ];
      names.ShouldNotContain("clearCache");
      await Task.CompletedTask;
    }

    private static void ShouldWarn(TestRunStats testRunStats, string methodName)
    {
      testRunStats.SignatureWarnings.Any(warning =>
        warning.Contains($".{methodName}'", StringComparison.Ordinal)).ShouldBeTrue();
    }

    private static void ShouldNotWarn(TestRunStats testRunStats, string methodName)
    {
      testRunStats.SignatureWarnings.Any(warning =>
        warning.Contains($".{methodName}'", StringComparison.Ordinal)).ShouldBeFalse();
    }

    private static void RestoreRegistrations(Type[] saved)
    {
      TestRunner.ClearRegisteredTests();
      MethodInfo methodInfo = typeof(TestRunner).GetMethod(nameof(TestRunner.RegisterTests))!;
      foreach (Type type in saved)
      {
        methodInfo.MakeGenericMethod(type).Invoke(null, null);
      }
    }
  }

  public class NearMissBesideRealFixture
  {
    public static async Task Real()
    {
      await Task.CompletedTask;
    }

    public static Task<int> ReturnsTaskOfInt() => Task.FromResult(1);

    public static ValueTask ReturnsValueTask() => ValueTask.CompletedTask;

    public static async ValueTask<int> ReturnsValueTaskOfInt()
    {
      await Task.CompletedTask;
      return 1;
    }

    public static async void AsyncVoidMethod()
    {
      await Task.CompletedTask;
    }

    public static async Task OpenGeneric<T>()
    {
      await Task.CompletedTask;
    }

    public static void OrdinaryVoid()
    {
    }
  }

  public class OnlyNearMissFixture
  {
    public static Task<int> ReturnsTaskOfInt() => Task.FromResult(1);
  }

  public class BadSetupFixture
  {
    public static int BodyRuns;
    public static int CleanUpRuns;

    public static void Reset()
    {
      BodyRuns = 0;
      CleanUpRuns = 0;
    }

    public static void Setup()
    {
    }

    public static async Task CleanUp()
    {
      CleanUpRuns++;
      await Task.CompletedTask;
    }

    public static async Task Only()
    {
      BodyRuns++;
      await Task.CompletedTask;
    }
  }

  public class EmptyBadHookFixture
  {
    public static void Setup()
    {
    }
  }

  public class BadCleanUpFixture
  {
    public static int BodyRuns;

    public static ValueTask CleanUp() => ValueTask.CompletedTask;

    public static async Task Only()
    {
      BodyRuns++;
      await Task.CompletedTask;
    }
  }

  public class SignatureBaseHooks
  {
    public static void SetupOnce()
    {
    }
  }

  public class SignatureDerivedHooks : SignatureBaseHooks
  {
    public static int BodyRuns;

    public static async Task Only()
    {
      BodyRuns++;
      await Task.CompletedTask;
    }
  }

  public class FilterKeepsRealFixture
  {
    public static async Task Only()
    {
      await Task.CompletedTask;
    }
  }

  public class WidgetTests
  {
    public static async Task Only()
    {
      await Task.CompletedTask;
    }
  }

  public class MyTestsHelper
  {
    public static async Task Only()
    {
      await Task.CompletedTask;
    }
  }

  public class TestsTests
  {
    public static async Task Only()
    {
      await Task.CompletedTask;
    }
  }

  public class SnapshotProbe
  {
    public static async Task Only()
    {
      await Task.CompletedTask;
    }
  }

  public class EmptyRegistrationMarker
  {
  }

  [TestTag("Jaribu")]
  public class TagFilterMissMarker
  {
    public static async Task Only()
    {
      await Task.CompletedTask;
    }
  }

  [TestTag("macos")]
  public class TagFilterHitMarker
  {
    public static async Task Only()
    {
      await Task.CompletedTask;
    }
  }
}
