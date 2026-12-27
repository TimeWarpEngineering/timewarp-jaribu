# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5d644b19319ae809a8c7dfcaaa32e436d53c3816..7a20c72779336b8199f93d4f1c0b0ea4768788e8
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-jaribu/tautology-executor.cs:80

Violation. The tautology report calls a self-skipped test a failure. Trigger (produced by the new API): any test that calls TestRunner.Skip while tautology coverage or prove mode is on. [Skip] returns before TautologyExecutor, so this change is what first lets a Skipped baseline reach it. Skipped then falls into the `State != TestNodeState.Passed` branch, which records rule `failed` with the reason "The test failed before a claim was broken." If the body skips before any instrumented assembly is loaded, the earlier `!instrumented && covered == 0` branch records an instrumentation violation instead. Impact: TautologyReport and the MTP jaribu.tautology.* metadata contradict the Skipped node. The node state itself stays Skipped. Fix: when the baseline state is Skipped, return the baseline node with no finding, before the scoring branches, which matches how [Skip] behaves. Add a sentence to that file's Design region. Recurrence: a test that runs a self-skipping fixture with tautology enabled and expects a Skipped node with no TautologyFinding.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-jaribu/test-runner.single-test.cs:193

Opportunity. The change taught FoldCleanupFailure to treat Skipped like Passed, but the matching branch for a cancelled CleanUp still checks only `testNodeInfo.State == TestNodeState.Passed`. Trigger (produced): a test skips itself and the caller token fires while its CleanUp is running. Impact: the node stays Skipped although its CleanUp was interrupted, so TestRunStats.FailedCount is 0 and Success is true for that class, and the span is not marked cancelled. A passing body in the same position becomes Cancelled. The RunTests exit code is still 1 because it reads the token. Fix: use `testNodeInfo.State is TestNodeState.Passed or TestNodeState.Skipped` there too, and update the Design sentence "a passing body becomes Cancelled". Recurrence: a test beside CleanUp_Should_CancelAPassingBody in test-runner.cancellation.cs with a body that skips.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: readme.md:15

Opportunity, documentation drift. TestRunner.Skip(reason) is a new public API that replaces a deleted one, but only agent.md describes it. The readme covers only [Skip] (Features list and the example near line 372), and so does documentation/architecture.md (Attributes table, line 39). Trigger: a test author, such as whoever moves the timewarp-amuru calls, looks for how to skip at run time and finds only the attribute. Impact: the replacement for TestSkipped is hard to find, and its rules are not written down for users. Fix: add a short readme example, and one sentence in architecture.md: Skip ends the body, the node is Skipped with that reason, CleanUp still runs and can turn the node into an error, and a skip thrown from a hook or fixture is a failure. Recurrence: none proposed; this is a judgment on docs.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-jaribu/test-runner.single-test.cs:12

Opportunity, stale Design region. It says "Exceptions from the body, or from a Setup task, are Failed, sync or async." That is no longer true: a TestSkippedException from the body is Skipped, and only the same exception from Setup is Failed. Trigger: a reader or agent uses this region as the statement of intent for outcome mapping. Impact: it contradicts the new rule in test-runner.invocation.cs. Fix: add that TestRunner.Skip from the body is Skipped with its reason and no exception on the node, while a skip thrown by Setup stays a failure. This can go in with the M2 edit to the same region. Recurrence: none proposed.

## Reviewer summary

Round 1 review of task 099 at 7a20c72. The main change is right: TestRunner.Skip(reason) ends a sync or async test body, and the test is reported as Skipped in the node, the totals and the durations file. CleanUp still runs, and a cleanup failure still fails the run. TestHelpers.TestSkipped is gone and nothing in this repo still calls it.

Four findings are open:
- M1 (bug): the tautology report says a self-skipped test "failed".
- M2 (suggestion): if the run is cancelled during CleanUp, a self-skipped test stays Skipped, while a passing test becomes Cancelled.
- M3 (suggestion): the readme and architecture page do not mention the new API.
- M4 (nit): a Design region still says every exception from the body is Failed.

The goal restatement matches the task, so there is no misread. The seven timewarp-amuru calls are recommendation T6, filed as timewarp-amuru#206, and wait for this release.

I ran no build, tests or audit; these findings come from reading the code and the recorded results. That record covers the build, four targeted test files and the audit. It does not cover tautology mode or cancellation during CleanUp after a skip.

I added a short review note to work.md under Results. The disposition is still to be written after the fix pass.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
