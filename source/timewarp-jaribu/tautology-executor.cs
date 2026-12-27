namespace TimeWarp.Jaribu;

#region Purpose
// Runs one test under coverage or prove mode and attaches the score.
#endregion

#region Design
// The baseline attempt is the result a normal run would report. Prove mode then
// breaks one claim at a time. A kill is a failing attempt. The following restore
// attempt must pass. A test that still passes while the member throws is unproven.
// A skipped baseline has no claim to score and gets no finding, just like [Skip].
// No [Proves] uses the most specific production method the test called directly.
// Dispose and a reset are set aside when another direct call remains.
// KnownTautology skips the break and is not a strict failure.
// An assembly with no instrumentation marker and no hits is a warning, and strict
// mode fails the run. It is not reported as zero coverage.

// A broken runner method can throw outside the test body. That still kills the attempt.
#endregion

internal static class TautologyExecutor
{
  public static async Task<TestNodeInfo> RunAsync(
    Func<CancellationToken, Task<TestNodeInfo>> runOnce,
    MethodInfo methodInfo,
    TautologyOptions tautologyOptions,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(runOnce);
    ArgumentNullException.ThrowIfNull(methodInfo);
    ArgumentNullException.ThrowIfNull(tautologyOptions);
    if (!tautologyOptions.Enabled)
    {
      return await runOnce(cancellationToken).ConfigureAwait(false);
    }

    (TestNodeInfo baselineTestNodeInfo, IReadOnlyList<TautologyProbe.Hit> hits) = await AttemptAsync(
      runOnce,
      methodInfo,
      brokenPrefixes: null,
      cancellationToken).ConfigureAwait(false);
    if (baselineTestNodeInfo.State == TestNodeState.Skipped)
    {
      return baselineTestNodeInfo;
    }

    List<TautologyProbe.Hit> production = ProductionHits(hits, methodInfo);
    int covered = DistinctCount(production);
    string location = TautologyLocation.Format(methodInfo);
    double seconds = Seconds(baselineTestNodeInfo);
    TestRunner.MethodMetadata methodMetadata = TestRunner.GetMethodMetadata(methodInfo);
    KnownTautologyAttribute? knownTautologyAttribute = methodMetadata.CurrentKnownTautologyAttribute;
    ProvesAttribute[] explicitClaims = methodMetadata.Proves();
    bool instrumented = TautologyProbe.AnyInstrumented();

    if (knownTautologyAttribute is not null)
    {
      TautologyFinding tautologyFinding = Score(
        baselineTestNodeInfo,
        "known",
        knownTautologyAttribute.Reason,
        location,
        covered,
        proven: 0,
        seconds,
        violation: false,
        known: true);
      return baselineTestNodeInfo with { Tautology = tautologyFinding };
    }

    if (!instrumented && covered == 0)
    {
      TautologyFinding tautologyFinding = Score(
        baselineTestNodeInfo,
        "instrumentation",
        "Per-test coverage needs JaribuInstrument=true on the production project. That project references TimeWarp.Jaribu with PrivateAssets=\"all\", or it sets JaribuProbeAssembly.",
        location,
        covered: 0,
        proven: 0,
        seconds,
        violation: true,
        known: false);
      return Finish(baselineTestNodeInfo, tautologyFinding, tautologyOptions);
    }

    if (baselineTestNodeInfo.State != TestNodeState.Passed)
    {
      TautologyFinding tautologyFinding = Score(
        baselineTestNodeInfo,
        "failed",
        "The test failed before a claim was broken.",
        location,
        covered,
        proven: 0,
        seconds,
        violation: false,
        known: false);
      return baselineTestNodeInfo with { Tautology = tautologyFinding };
    }

    bool missingClaim = tautologyOptions.RequireClaims && explicitClaims.Length == 0;
    if (covered == 0)
    {
      string reason = missingClaim
        ? "Missing [Proves] claim. Zero production methods covered."
        : "Zero production methods covered.";
      return Finish(
        baselineTestNodeInfo,
        Score(baselineTestNodeInfo, "coverage", reason, location, 0, 0, seconds, violation: true, known: false),
        tautologyOptions);
    }

    if (!tautologyOptions.Prove)
    {
      string reason = missingClaim
        ? "Missing [Proves] claim. Covered " + covered.ToString(CultureInfo.InvariantCulture) + " production methods."
        : "Covered " + covered.ToString(CultureInfo.InvariantCulture) + " production methods.";
      string rule = missingClaim ? "claim" : "coverage";
      return Finish(
        baselineTestNodeInfo,
        Score(baselineTestNodeInfo, rule, reason, location, covered, 0, seconds, missingClaim, known: false),
        tautologyOptions);
    }

    List<TautologyClaim> claims = [];
    List<string> unresolved = [];
    if (explicitClaims.Length > 0)
    {
      foreach (ProvesAttribute provesAttribute in explicitClaims)
      {
        if (TautologyClaim.TryFrom(provesAttribute.Type, provesAttribute.MethodName, out TautologyClaim currentTautologyClaim, out string error))
        {
          claims.Add(currentTautologyClaim);
        }
        else
        {
          unresolved.Add(error);
        }
      }
    }
    else if (!missingClaim && TautologyInference.InferToken(production) is string inferredToken &&
             TautologyClaim.FromToken(inferredToken) is TautologyClaim tautologyClaim)
    {
      claims.Add(tautologyClaim);
    }

    if (claims.Count == 0)
    {
      string reason = unresolved.Count > 0
        ? string.Join(" ", unresolved)
        : "Missing [Proves] claim.";
      return Finish(
        baselineTestNodeInfo,
        Score(
          baselineTestNodeInfo,
          "claim",
          reason,
          location,
          covered,
          0,
          seconds,
          violation: true,
          known: false),
        tautologyOptions);
    }

    int proven = 0;
    List<string> unproven = [.. unresolved];
    TestNodeInfo reportedTestNodeInfo = baselineTestNodeInfo;
    foreach (TautologyClaim currentTautologyClaim in claims)
    {
      if (cancellationToken.IsCancellationRequested)
      {
        break;
      }

      (TestNodeInfo brokenTestNodeInfo, _) = await AttemptAsync(
        runOnce,
        methodInfo,
        currentTautologyClaim.Prefixes,
        cancellationToken).ConfigureAwait(false);
      seconds += Seconds(brokenTestNodeInfo);
      if (!TestRunStats.IsFailingState(brokenTestNodeInfo.State))
      {
        unproven.Add(currentTautologyClaim.Display);
        continue;
      }

      (TestNodeInfo restoredTestNodeInfo, _) = await AttemptAsync(
        runOnce,
        methodInfo,
        brokenPrefixes: null,
        cancellationToken).ConfigureAwait(false);
      seconds += Seconds(restoredTestNodeInfo);
      if (restoredTestNodeInfo.State != TestNodeState.Passed)
      {
        unproven.Add(currentTautologyClaim.Display + " (restore failed)");
        continue;
      }

      proven++;
      reportedTestNodeInfo = restoredTestNodeInfo;
    }

    bool inferredClaim = explicitClaims.Length == 0;
    string claimRule = inferredClaim ? "inferred:" + claims[0].Display : "claim:" + claims[0].Display;
    if (unproven.Count > 0)
    {
      string reason = "Unproven: " + string.Join(", ", unproven) + ".";
      if (missingClaim)
      {
        reason = "Missing [Proves] claim. " + reason;
      }

      return Finish(
        reportedTestNodeInfo,
        Score(reportedTestNodeInfo, claimRule, reason, location, covered, proven, seconds, violation: true, known: false),
        tautologyOptions);
    }

    string proved = "Proved " + proven.ToString(CultureInfo.InvariantCulture) + " claim(s).";
    if (missingClaim)
    {
      return Finish(
        reportedTestNodeInfo,
        Score(
          reportedTestNodeInfo,
          "claim",
          "Missing [Proves] claim. " + proved,
          location,
          covered,
          proven,
          seconds,
          violation: true,
          known: false),
        tautologyOptions);
    }

    return Finish(
      reportedTestNodeInfo,
      Score(reportedTestNodeInfo, claimRule, proved, location, covered, proven, seconds, violation: false, known: false),
      tautologyOptions);
  }

  private static async Task<(TestNodeInfo Node, IReadOnlyList<TautologyProbe.Hit> Hits)> AttemptAsync(
    Func<CancellationToken, Task<TestNodeInfo>> runOnce,
    MethodInfo methodInfo,
    IReadOnlyList<string>? brokenPrefixes,
    CancellationToken cancellationToken)
  {
    TautologyProbe.Scope scope = TautologyProbe.Push(brokenPrefixes);
    try
    {
      try
      {
        TestNodeInfo testNodeInfo = await runOnce(cancellationToken).ConfigureAwait(false);
        return (testNodeInfo, scope.Snapshot());
      }
      catch (ProbeBrokenException probeBrokenException)
      {
        string typeName = methodInfo.DeclaringType?.FullName ?? methodInfo.DeclaringType?.Name ?? "Test";
        string uid = typeName + "." + methodInfo.Name;
        TestNodeInfo testNodeInfo = new(
          uid,
          methodInfo.Name,
          TestNodeState.Failed,
          TimeSpan.Zero,
          probeBrokenException,
          probeBrokenException.Message,
          Method: methodInfo);
        return (testNodeInfo, scope.Snapshot());
      }
    }
    finally
    {
      TautologyProbe.Pop(scope);
    }
  }

  private static List<TautologyProbe.Hit> ProductionHits(IReadOnlyList<TautologyProbe.Hit> hits, MethodInfo methodInfo)
  {
    string testAssembly = methodInfo.DeclaringType?.Assembly.GetName().Name ?? string.Empty;
    List<TautologyProbe.Hit> production = [];
    foreach (TautologyProbe.Hit hit in hits)
    {
      int bar = hit.Token.IndexOf('|', StringComparison.Ordinal);
      if (bar <= 0)
      {
        continue;
      }

      if (string.Equals(hit.Token[..bar], testAssembly, StringComparison.Ordinal))
      {
        continue;
      }

      int paren = hit.Token.IndexOf('(', StringComparison.Ordinal);
      string head = paren >= 0 ? hit.Token[..paren] : hit.Token;
      if (head.Contains('<', StringComparison.Ordinal))
      {
        continue;
      }

      production.Add(hit);
    }

    return production;
  }

  private static int DistinctCount(List<TautologyProbe.Hit> hits)
  {
    HashSet<string> seen = [];
    foreach (TautologyProbe.Hit hit in hits)
    {
      seen.Add(hit.Token);
    }

    return seen.Count;
  }

  private static TautologyFinding Score(
    TestNodeInfo testNodeInfo,
    string rule,
    string reason,
    string location,
    int covered,
    int proven,
    double seconds,
    bool violation,
    bool known)
  {
    double kills = proven == 0
      ? 0
      : seconds <= 0 ? double.PositiveInfinity : proven / seconds;
    return new TautologyFinding(
      testNodeInfo.Uid,
      rule,
      reason,
      location,
      covered,
      proven,
      seconds,
      kills,
      violation,
      known);
  }

  private static TestNodeInfo Finish(
    TestNodeInfo testNodeInfo,
    TautologyFinding tautologyFinding,
    TautologyOptions tautologyOptions)
  {
    if (tautologyFinding.Violation && tautologyOptions.Strict && testNodeInfo.State == TestNodeState.Passed)
    {
      return testNodeInfo with
      {
        State = TestNodeState.Failed,
        Message = tautologyFinding.Reason,
        Exception = new TautologyException(tautologyFinding.Reason),
        Tautology = tautologyFinding
      };
    }

    return testNodeInfo with { Tautology = tautologyFinding };
  }

  private static double Seconds(TestNodeInfo testNodeInfo)
  {
    return testNodeInfo.Duration?.TotalSeconds ?? 0;
  }
}
