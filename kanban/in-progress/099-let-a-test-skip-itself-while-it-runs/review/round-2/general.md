# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 7a20c72779336b8199f93d4f1c0b0ea4768788e8..77d7737afbb6fc61652620728dc591c98c5d0fd5
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-jaribu/tautology-executor.cs:42

Violation. The tautology report called a self-skipped test a failure, or an instrumentation violation when nothing was instrumented. Trigger (produced): TestRunner.Skip while tautology coverage or prove mode is on. Fixed in 6e25794: a Skipped baseline returns before any scoring branch, including the instrumentation check, and the Design region says so. RuntimeSkip_Should_EndTheBodyAndReportTheReason now also runs with Prove and Strict on and expects no finding on the node or the run.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-jaribu/test-runner.single-test.cs:195

Opportunity. A CleanUp cancelled by the caller token left a self-skipped test as Skipped, while a passing test became Cancelled. Fixed in 6e25794: the branch now checks for Passed or Skipped, and the Design sentence matches. CleanUp_Should_CancelAPassingOrSkippedBody covers both bodies and checks one failure and zero skips. The removed CleanUpFinished assertion is replaced by checking that the held task is still incomplete, which proves the same thing, and work.md gives the reason.

### M3 — Severity: suggestion — Status: fixed

- Location: readme.md:378

Opportunity, documentation drift. The readme and architecture page did not mention TestRunner.Skip. Fixed in 6e25794: the readme has a feature line, an example and the outcome rules, and documentation/architecture.md line 34 states the same rules. Both match the code: the body ends, the node is Skipped with the reason, CleanUp still runs and can change the outcome, and a skip from a hook or fixture fails the run.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-jaribu/test-runner.single-test.cs:12

Opportunity, stale Design region. It said every exception from the body is Failed. Fixed in 6e25794: it now says TestRunner.Skip in the body yields Skipped with the reason and no exception on the node, and that Setup exceptions, including a skip, are Failed.

### M5 — Severity: nit — Status: wontfix

- Location: skills/tw-jaribu/SKILL.md:272

Opportunity, documentation drift. The repo's tw-jaribu skill lists only [Skip("reason")], and its 'Valid reasons to skip' section names unavailable infrastructure without naming TestRunner.Skip(reason). Trigger (produced): an agent writing a test with a missing prerequisite loads this skill and finds only the attribute. Impact: the runtime skip is harder to find; no behavior is wrong. Fix: add one line on TestRunner.Skip(reason) next to the [Skip] row. Recurrence: none proposed; this is a judgment on docs. Wontfix rationale: the readme, the architecture page and agent.md already document the API, the file is outside the fix delta, and one line does not justify another fix pass. Add it the next time the skill is edited.

## Reviewer notes

I reviewed the fix delta since round 1 (52c3820..77d7737; product changes are all in 6e25794) and checked each earlier finding against the code.

M1: the early return for a Skipped baseline sits before every scoring branch, so neither the 'failed' rule nor the instrumentation rule can apply. The later prove attempts still treat a skip as unproven or as a failed restore, which is right because the baseline passed.

M2: the cancelled CleanUp branch now matches FoldCleanupFailure in treating Skipped like Passed. The node becomes Cancelled, so the class totals and the span follow from its state.

M3 and M4: the new text matches InvokeAsync and the cleanup handling.

Tests: the strict prove case would have failed before the fix, because the old code always attached a finding to the skipped node. In the cancellation fixture, the CleanUpFinished counter was replaced by a check that the held task is still incomplete. That is equivalent evidence, with the reason recorded, so it does not weaken the test.

The goal restatement still matches the task, so there is no misread. The seven timewarp-amuru calls are kanban task 206 in that repo's backlog and wait for the release.

The recorded validation covers both behaviour fixes: skip tests 8/8, cancellation tests 14/14, build passed, audit with zero failures. I ran no gates and no targeted command.

One new nit, M5, is recorded as wontfix: the tw-jaribu skill does not mention the runtime skip. No finding is open.
