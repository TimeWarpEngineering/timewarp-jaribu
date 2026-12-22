#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj

#region Purpose
// Locks overload uids, invariant argument text, FormatTestName scope, and [Input(null)].
#endregion

#region Design
// Fixtures are not registered. The meta-tests drive them through DiscoverTestCases,
// RunTestsAsync, and the public identity helpers. Culture is set to de-DE around
// the formatting checks and restored before the method returns.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  using System.Globalization;
  using System.Reflection;

  [TestTag("Jaribu")]
  public class CaseDisplay_Given_
  {
    private static readonly int[] SampleValues = [1, 2];

    [ModuleInitializer]
    internal static void Register() => RegisterTests<CaseDisplay_Given_>();

    [Proves(typeof(TestCaseIdentity), nameof(TestCaseIdentity.FormatReportedName))]
    public static async Task Overloads_Should_KeepDistinctUids()
    {
      Type overloadedType = typeof(OverloadFixture);
      List<ReportedTestCase> discovered = [.. TestRunner.DiscoverTestCases(overloadedType)];
      discovered.Count.ShouldBe(2);
      string intUid = $"{overloadedType.FullName}.Sum(System.Int32)[0]";
      string stringUid = $"{overloadedType.FullName}.Sum(System.String)[0]";
      discovered.ShouldContain(reportedTestCase => reportedTestCase.Uid == intUid);
      discovered.ShouldContain(reportedTestCase => reportedTestCase.Uid == stringUid);
      discovered.ShouldNotContain(reportedTestCase => reportedTestCase.Uid.EndsWith(".Sum[0]", StringComparison.Ordinal));

      ReportedTestCase intCaseReportedTestCase = discovered.Single(reportedTestCase => reportedTestCase.Uid == intUid);
      ReportedTestCase stringCaseReportedTestCase = discovered.Single(reportedTestCase => reportedTestCase.Uid == stringUid);
      intCaseReportedTestCase.DisplayName.ShouldBe("Sum(System.Int32)(2)");
      stringCaseReportedTestCase.DisplayName.ShouldBe("Sum(System.String)(\"two\")");

      CollectingSink collectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync(overloadedType, collectingSink);
      testRunStats.PassedCount.ShouldBe(2);
      testRunStats.FailedCount.ShouldBe(0);
      collectingSink.Results.Single(testNodeInfo => testNodeInfo.Uid == intUid).DisplayName.ShouldBe(intCaseReportedTestCase.DisplayName);
      collectingSink.Results.Single(testNodeInfo => testNodeInfo.Uid == stringUid).DisplayName.ShouldBe(stringCaseReportedTestCase.DisplayName);

      Type singleType = typeof(SingleSumFixture);
      MethodInfo methodInfo = singleType.GetMethod(nameof(SingleSumFixture.Sum))!;
      TestCaseIdentity.MethodUid(singleType, methodInfo).ShouldBe($"{singleType.FullName}.Sum");
      TestCaseIdentity.FormatReportedName(singleType, methodInfo, parameters: null).ShouldBe(nameof(SingleSumFixture.Sum));
    }

    [Proves(typeof(TestCaseIdentity), nameof(TestCaseIdentity.MethodUid))]
    public static async Task GenericOverloads_Should_UseParameterTypeNames()
    {
      Type type = typeof(GenericOverloadFixture);
      MethodInfo[] methods = [.. type.GetMethods(BindingFlags.Public | BindingFlags.Static).Where(methodInfo => methodInfo.Name == "Row")];
      methods.Length.ShouldBe(2);
      string intUid = TestCaseIdentity.MethodUid(type, methods.Single(methodInfo => methodInfo.GetParameters()[0].ParameterType == typeof(List<int>)));
      string stringUid = TestCaseIdentity.MethodUid(type, methods.Single(methodInfo => methodInfo.GetParameters()[0].ParameterType == typeof(List<string>)));
      intUid.ShouldBe($"{type.FullName}.Row(System.Collections.Generic.List<System.Int32>)");
      stringUid.ShouldBe($"{type.FullName}.Row(System.Collections.Generic.List<System.String>)");
      intUid.ShouldNotBe(stringUid);
      await Task.CompletedTask;
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task Arguments_Should_FormatInvariantlyUnderGermanCulture()
    {
      CultureInfo originalCultureInfo = CultureInfo.CurrentCulture;
      CultureInfo originalUiCultureInfo = CultureInfo.CurrentUICulture;
      try
      {
        CultureInfo cultureInfo = CultureInfo.GetCultureInfo("de-DE");
        CultureInfo.CurrentCulture = cultureInfo;
        CultureInfo.CurrentUICulture = cultureInfo;

        string direct = TestCaseIdentity.FormatDisplayName(
          "AddsNumbers",
          [1234.5, "1", 1, SampleValues, "say \"hi\""]);
        direct.ShouldBe("AddsNumbers(1234.5, \"1\", 1, [1, 2], \"say \\\"hi\\\"\")");
        direct.ShouldNotContain("1234,5");
        direct.ShouldNotContain("System.Int32[]");

        Type type = typeof(FormatFixture);
        List<ReportedTestCase> discovered = [.. TestRunner.DiscoverTestCases(type)];
        discovered.Select(reportedTestCase => reportedTestCase.DisplayName).ShouldBe(
        [
          "Show(1234.5)",
          "Show(\"1\")",
          "Show(1)",
          "Show([1, 2])"
        ]);

        MethodInfo methodInfo = type.GetMethod(nameof(FormatFixture.Show))!;
        string fallback = TestCaseIdentity.CaseUid(type, methodInfo, inputOrdinal: null, [1234.5, "1"]);
        fallback.ShouldBe($"{type.FullName}.Show(1234.5, \"1\")");

        CollectingSink collectingSink = new();
        TestRunStats testRunStats = await TestRunner.RunTestsAsync(type, collectingSink);
        testRunStats.PassedCount.ShouldBe(4);
        testRunStats.FailedCount.ShouldBe(0);
        collectingSink.Results.Select(testNodeInfo => testNodeInfo.DisplayName).ShouldBe(discovered.Select(reportedTestCase => reportedTestCase.DisplayName));
      }
      finally
      {
        CultureInfo.CurrentCulture = originalCultureInfo;
        CultureInfo.CurrentUICulture = originalUiCultureInfo;
      }
    }

    [Proves(typeof(TestHelpers), nameof(TestHelpers.FormatTestName))]
    public static async Task FormatTestName_Should_TouchTheMethodNameOnly()
    {
      TestHelpers.FormatTestName("CatchAllInOptionShouldFail").ShouldBe("Catch All In Option Should Fail");
      TestHelpers.FormatTestName("Method(Foo, Bar)").ShouldBe("Method(Foo, Bar)");
      TestHelpers.FormatTestName("AddsNumbers(Foo, Bar)").ShouldBe("Adds Numbers(Foo, Bar)");

      using TimeWarp.Terminal.TestTerminal testTerminal = new();
      using TerminalSink terminalSink = new(testTerminal);
      await terminalSink.OnTestStartedAsync(new TestNodeInfo(
        "uid",
        "AddsNumbers(Foo, Bar)",
        TestNodeState.InProgress));
      testTerminal.Output.ShouldContain("Adds Numbers(Foo, Bar)");
      testTerminal.Output.ShouldNotContain("Adds Numbers( Foo");
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task NullInput_Should_BindOneNullArgument()
    {
      Type type = typeof(NullInputFixture);
      List<ReportedTestCase> discovered = [.. TestRunner.DiscoverTestCases(type)];
      discovered.Count.ShouldBe(1);
      discovered[0].Uid.ShouldBe($"{type.FullName}.OneNull[0]");
      discovered[0].DisplayName.ShouldBe("OneNull(null)");
      discovered[0].Parameters.ShouldNotBeNull();
      discovered[0].Parameters!.Count.ShouldBe(1);
      discovered[0].Parameters![0].ShouldBeNull();

      CollectingSink collectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync(type, collectingSink);
      testRunStats.PassedCount.ShouldBe(1);
      testRunStats.FailedCount.ShouldBe(0);
      collectingSink.Results.Single().DisplayName.ShouldBe("OneNull(null)");
      NullInputFixture.SawNull.ShouldBeTrue();
    }

    [Proves(typeof(TestRunner), nameof(TestRunner.RunTestsAsync))]
    public static async Task InputOrder_Should_FollowSourceOrder()
    {
      Type type = typeof(OrderFixture);
      List<ReportedTestCase> discovered = [.. TestRunner.DiscoverTestCases(type)];
      discovered.Count.ShouldBe(4);
      discovered[0].Uid.ShouldEndWith("Letters[0]");
      discovered[1].Uid.ShouldEndWith("Letters[1]");
      discovered[2].Uid.ShouldEndWith("Paint[0]");
      discovered[3].Uid.ShouldEndWith("Paint[1]");
      discovered[0].Parameters.ShouldNotBeNull();
      discovered[0].Parameters![0].ShouldBe("b");
      discovered[1].Parameters![0].ShouldBe("a");
      discovered[2].Parameters![0].ShouldBe(OrderFixture.SampleColor.Blue);
      discovered[3].Parameters![0].ShouldBe(OrderFixture.SampleColor.Red);
      discovered[2].DisplayName.ShouldBe("Paint(Blue)");
      discovered[3].DisplayName.ShouldBe("Paint(Red)");

      CollectingSink collectingSink = new();
      TestRunStats testRunStats = await TestRunner.RunTestsAsync(type, collectingSink);
      testRunStats.PassedCount.ShouldBe(4);
      testRunStats.FailedCount.ShouldBe(0);
      collectingSink.Results[0].Uid.ShouldBe(discovered[0].Uid);
      collectingSink.Results[2].State.ShouldBe(TestNodeState.Passed);
    }

    private sealed class CollectingSink : ITestResultSink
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

    private sealed class OverloadFixture
    {
      [Input(2)]
      public static async Task Sum(int value)
      {
        value.ShouldBe(2);
        await Task.CompletedTask;
      }

      [Input("two")]
      public static async Task Sum(string value)
      {
        value.ShouldBe("two");
        await Task.CompletedTask;
      }
    }

    private sealed class SingleSumFixture
    {
      public static async Task Sum(int value)
      {
        _ = value;
        await Task.CompletedTask;
      }
    }

    private sealed class GenericOverloadFixture
    {
      public static Task Row(List<int> values)
      {
        _ = values;
        return Task.CompletedTask;
      }

      public static Task Row(List<string> values)
      {
        _ = values;
        return Task.CompletedTask;
      }
    }

    private sealed class FormatFixture
    {
      [Input(1234.5)]
      [Input("1")]
      [Input(1)]
      [Input(new[] { 1, 2 })]
      public static async Task Show(object? value)
      {
        value.ShouldNotBeNull();
        await Task.CompletedTask;
      }
    }

    private sealed class NullInputFixture
    {
      public static bool SawNull;

      [Input(null)]
      public static async Task OneNull(string? value)
      {
        SawNull = value is null;
        if (value is not null)
        {
          throw new InvalidOperationException("expected one null argument");
        }

        await Task.CompletedTask;
      }
    }

    private sealed class OrderFixture
    {
      [Input("b")]
      [Input("a")]
      public static async Task Letters(string value)
      {
        if (value is not "a" and not "b")
        {
          throw new InvalidOperationException(value);
        }

        await Task.CompletedTask;
      }

      [Input(SampleColor.Blue)]
      [Input(SampleColor.Red)]
      public static async Task Paint(SampleColor sampleColor)
      {
        if (sampleColor is not SampleColor.Blue and not SampleColor.Red)
        {
          throw new InvalidOperationException(sampleColor.ToString());
        }

        await Task.CompletedTask;
      }

      public enum SampleColor
      {
        Red = 2,
        Blue = 5
      }
    }
  }
}
