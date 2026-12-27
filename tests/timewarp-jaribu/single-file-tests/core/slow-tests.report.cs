#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-jaribu/timewarp-jaribu.csproj
#:include ../../../../tools/dev-cli/endpoints/slow-tests-report.cs
#:include ../../../../tools/dev-cli/endpoints/slow-tests-signoz.cs

#region Purpose
// Proves local ranking, cumulative share, and the SigNoz response fixture.
#endregion

#region Design
// The helpers are the same files the dev CLI compiles. This file does not
// include the Nuru command. SigNoz mode parses a saved JSON response and
// does not call SigNoz. Rank is p50, then p95. A high p95 with a low p50
// stays below a steady high p50. The MTP project lists those helpers itself
// because a normal project ignores #:include. Empty text is an invalid file.
// A records array with no rows is a report of no rows.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace SlowTests_
{
  using System.Text.Json;
  using DevCli.Commands;

  [TestTag("Jaribu")]
  public class Report_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Report_Given_>();

    public static async Task Ranking_Should_SortByDurationAndAccumulateTheShare()
    {
      IReadOnlyList<DurationRow> rows = SlowTestReport.Read(Sample);
      string share = SlowTestReport.FormatLocal(rows, top: 2, outcome: null, markdown: false, source: "sample.json");
      share.ShouldContain("Source: sample.json");
      share.ShouldContain("Top 2 of 4 hold 80.0% of 100.0 ms.");

      string text = SlowTestReport.FormatLocal(rows, top: 20, outcome: null, markdown: false, source: null);
      int slow = text.IndexOf("Slow", StringComparison.Ordinal);
      int mid = text.IndexOf("Mid", StringComparison.Ordinal);
      int fast = text.IndexOf("Fast", StringComparison.Ordinal);
      int skip = text.IndexOf("Skip", StringComparison.Ordinal);
      slow.ShouldBeGreaterThanOrEqualTo(0);
      mid.ShouldBeGreaterThan(slow);
      fast.ShouldBeGreaterThan(mid);
      skip.ShouldBeGreaterThan(fast);
      text.ShouldContain("50.0%");
      text.ShouldContain("80.0%");
      text.ShouldContain("100.0%");

      string passed = SlowTestReport.FormatLocal(rows, top: 20, outcome: "passed", markdown: true, source: null);
      passed.ShouldContain("| Class | Method | Case | Arguments | Outcome | Duration ms | Cumulative | Tags |");
      passed.ShouldContain("Slow");
      passed.ShouldContain("Mid");
      passed.ShouldNotContain("Fast");
      passed.ShouldNotContain("Skip");
      passed.ShouldContain("Top 2 of 2 hold 100.0% of 80.0 ms.");
      await Task.CompletedTask;
    }

    public static async Task EmptyFile_Should_ThrowInvalidOperation()
    {
      InvalidOperationException invalidOperationException = Should.Throw<InvalidOperationException>(
        () => SlowTestReport.Read(string.Empty));
      invalidOperationException.Message.ShouldBe("Durations file is empty.");
      SlowTestReport.Read("""{"records":[]}""").Count.ShouldBe(0);
      await Task.CompletedTask;
    }

    public static async Task SignozFixture_Should_RankByP50AheadOfAOneOffStall()
    {
      string request = SignozSlowTests.BuildRequestJson(1, 2, "passed", "example-repo");
      request.ShouldContain("TimeWarp.Jaribu");
      request.ShouldContain("jaribu.test");
      request.ShouldContain("durationNano");
      request.ShouldContain("\"alias\":\"count\"");
      request.ShouldContain("\"alias\":\"p50\"");
      request.ShouldContain("\"alias\":\"p95\"");
      request.ShouldContain("\"alias\":\"max\"");
      request.ShouldContain("\"alias\":\"failures\"");
      request.ShouldContain("\"fieldContext\":\"attribute\"");
      request.ShouldContain("jaribu.test.case.index");
      request.ShouldContain("1000");
      QueryParts durationsQueryParts = Query(request, "A");
      durationsQueryParts.Filter.ShouldContain("jaribu.test.outcome = 'passed'");
      durationsQueryParts.Filter.ShouldContain("resource.jaribu.repository.name = 'example-repo'");
      durationsQueryParts.Order.ShouldBe("p50");
      QueryParts failuresQueryParts = Query(request, "B");
      failuresQueryParts.Filter.ShouldContain("jaribu.test.outcome IN ('failed', 'timed_out', 'error', 'cancelled')");
      failuresQueryParts.Filter.ShouldNotContain("jaribu.test.outcome = 'passed'");
      failuresQueryParts.Filter.ShouldContain("resource.jaribu.repository.name = 'example-repo'");
      failuresQueryParts.Order.ShouldBe("failures");
      QueryParts openQueryParts = Query(SignozSlowTests.BuildRequestJson(1, 2, null, "example-repo"), "A");
      openQueryParts.Filter.ShouldNotContain("jaribu.test.outcome =");
      openQueryParts.Order.ShouldBe("p50");

      string fixture = ReadSignozFixture();
      IReadOnlyList<SignozGroup> live = SignozSlowTests.ParseResponse(fixture);
      live.Count.ShouldBe(5);
      live[0].Method.ShouldBe("Check_Should_FindNoRefusedEdge");
      live[0].Count.ShouldBe(24);
      live[0].P50Milliseconds.ShouldBe(118746.7132);
      live[0].P95Milliseconds.ShouldBe(169163.153595);
      live[0].MaxMilliseconds.ShouldBe(193507.181);
      live[0].CaseIndex.ShouldBeNull();

      System.Text.Json.Nodes.JsonNode responseJsonNode = System.Text.Json.Nodes.JsonNode.Parse(fixture)!;
      System.Text.Json.Nodes.JsonNode resultsJsonNode = responseJsonNode["data"]!["data"]!["results"]!;
      resultsJsonNode[0]!["data"] = System.Text.Json.Nodes.JsonNode.Parse("""
        [
          ["DurationProbeAlpha", "Should_Echo", 0, 2, 500000000, 800000000, 900000000],
          ["DurationProbeAlpha", "Should_Pass", null, 4, 1500000000, 2000000000, 3000000000],
          ["DurationProbeAlpha", "Should_StaySlow", null, 8, 2000000000, 2100000000, 2200000000],
          ["DurationProbeAlpha", "Should_StallOnce", null, 3, 100000000, 10000000000, 10000000000]
        ]
        """);
      resultsJsonNode[1]!["data"] = System.Text.Json.Nodes.JsonNode.Parse("""[["DurationProbeAlpha","Should_Pass",null,1]]""");
      IReadOnlyList<SignozGroup> groups = SignozSlowTests.ParseResponse(responseJsonNode.ToJsonString());
      resultsJsonNode[1]!["columns"]![3]!["aggregationIndex"] = 1;
      Should.Throw<InvalidOperationException>(() => SignozSlowTests.ParseResponse(responseJsonNode.ToJsonString()))
        .Message.ShouldContain("aggregation 0");
      resultsJsonNode[0]!["columns"]![2]!["columnType"] = "aggregation";
      Should.Throw<InvalidOperationException>(() => SignozSlowTests.ParseResponse(responseJsonNode.ToJsonString()))
        .Message.ShouldContain("jaribu.test.case.index");
      groups.Count.ShouldBe(4);
      groups[0].Method.ShouldBe("Should_StaySlow");
      groups[0].P50Milliseconds.ShouldBe(2000);
      groups[0].P95Milliseconds.ShouldBe(2100);
      groups[1].Method.ShouldBe("Should_Pass");
      groups[1].Count.ShouldBe(4);
      groups[1].P50Milliseconds.ShouldBe(1500);
      groups[1].P95Milliseconds.ShouldBe(2000);
      groups[1].MaxMilliseconds.ShouldBe(3000);
      groups[1].FailureRate.ShouldBe(0.25);
      groups[2].Method.ShouldBe("Should_Echo");
      groups[2].CaseIndex.ShouldBe(0);
      groups[2].FailureRate.ShouldBe(0);
      groups[3].Method.ShouldBe("Should_StallOnce");
      groups[3].P50Milliseconds.ShouldBe(100);
      groups[3].P95Milliseconds.ShouldBe(10000);
      groups[0].P50Milliseconds.ShouldBeGreaterThan(groups[3].P50Milliseconds);
      groups[3].P95Milliseconds.ShouldBeGreaterThan(groups[0].P95Milliseconds);
      string markdown = SignozSlowTests.Format(groups, top: 20, markdown: true, window: "7d", showFailureRate: true);
      markdown.ShouldContain("Source: SigNoz TimeWarp.Jaribu jaribu.test since 7d");
      markdown.ShouldContain("groups by p50.");
      markdown.ShouldContain("| Class | Method | Case | Count | p50 ms | p95 ms | Max ms | Failure rate |");
      markdown.ShouldContain("1500.0");
      markdown.ShouldContain("25.0%");
      int steady = markdown.IndexOf("Should_StaySlow", StringComparison.Ordinal);
      int stall = markdown.IndexOf("Should_StallOnce", StringComparison.Ordinal);
      steady.ShouldBeGreaterThanOrEqualTo(0);
      stall.ShouldBeGreaterThan(steady);
      string filtered = SignozSlowTests.Format(groups, top: 20, markdown: true, window: "7d", showFailureRate: false);
      filtered.ShouldContain("Failure rate is blank because --outcome filters the group count.");
      filtered.ShouldNotContain("%");
      SignozSlowTests.RequirementMessage(null, null).ShouldBe("Set SIGNOZ_URL and SIGNOZ_API_KEY.");
      await Task.CompletedTask;
    }

    public static async Task SignozFixture_Should_AcceptNullRowsOnlyWithValidColumns()
    {
      System.Text.Json.Nodes.JsonNode responseJsonNode = System.Text.Json.Nodes.JsonNode.Parse(ReadSignozFixture())!;
      System.Text.Json.Nodes.JsonNode resultsJsonNode = responseJsonNode["data"]!["data"]!["results"]!;
      resultsJsonNode[1]!["data"] = null;
      IReadOnlyList<SignozGroup> groups = SignozSlowTests.ParseResponse(responseJsonNode.ToJsonString());
      groups.Count.ShouldBe(5);
      groups[0].Method.ShouldBe("Check_Should_FindNoRefusedEdge");
      foreach (SignozGroup signozGroup in groups)
      {
        signozGroup.FailureRate.ShouldBe(0);
      }

      resultsJsonNode[0]!["data"] = null;
      SignozSlowTests.ParseResponse(responseJsonNode.ToJsonString()).Count.ShouldBe(0);
      resultsJsonNode[1]!["columns"]![3]!["aggregationIndex"] = 1;
      Should.Throw<InvalidOperationException>(() => SignozSlowTests.ParseResponse(responseJsonNode.ToJsonString()))
        .Message.ShouldContain("aggregation 0");
      await Task.CompletedTask;
    }

    private static string ReadSignozFixture() =>
      File.ReadAllText(Path.Combine(
        FindRepoRoot(),
        "tests",
        "timewarp-jaribu",
        "single-file-tests",
        "core",
        "fixtures",
        "signoz-slow-tests.json"));

    private static QueryParts Query(string json, string name)
    {
      using JsonDocument jsonDocument = JsonDocument.Parse(json);
      JsonElement queries = jsonDocument.RootElement.GetProperty("compositeQuery").GetProperty("queries");
      foreach (JsonElement query in queries.EnumerateArray())
      {
        JsonElement spec = query.GetProperty("spec");
        if (spec.GetProperty("name").GetString() != name)
        {
          continue;
        }

        string filter = spec.GetProperty("filter").GetProperty("expression").GetString() ?? string.Empty;
        string order = spec.GetProperty("order")[0].GetProperty("key").GetProperty("name").GetString() ?? string.Empty;
        return new QueryParts(filter, order);
      }

      throw new InvalidOperationException("Query " + name + " was not in the request.");
    }

    private readonly record struct QueryParts(string Filter, string Order);

    private const string Sample =
      """
      {
        "records": [
          {"class":"A","method":"Fast","caseIndex":null,"arguments":null,"outcome":"failed","durationMilliseconds":20,"tags":[]},
          {"class":"A","method":"Slow","caseIndex":null,"arguments":null,"outcome":"passed","durationMilliseconds":50,"tags":["Suite"]},
          {"class":"A","method":"Skip","caseIndex":null,"arguments":null,"outcome":"skipped","durationMilliseconds":null,"tags":[]},
          {"class":"A","method":"Mid","caseIndex":null,"arguments":null,"outcome":"passed","durationMilliseconds":30,"tags":[]}
        ]
      }
      """;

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

      throw new DirectoryNotFoundException("timewarp-jaribu.slnx was not found.");
    }
  }
}
