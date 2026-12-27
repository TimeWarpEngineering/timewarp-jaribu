# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d23227fa7a9ef0b7def46614c956f1d2e6b6da88..74124922adbe48f4e95eb110523132d28a1cfb08
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-jaribu/test-runner.class-run.cs:148

Opportunity. The one piece of new control flow in the run loop has no test. When SetupOnce is cancelled, cancelledSetupMethodInfo keeps the loop going past the fired token so every selected row of that method is reported Cancelled, then stops at the next method. The Design region states this rule. Trigger (produced): the caller token fires during SetupOnce and the first executing method has two or more [Input] rows. The only SetupOnce cancellation fixture, SetupOnceHoldFixture (test-runner.cancellation.fixtures.cs:122), has one method with no inputs. Impact: deleting the cancelledSetupMethodInfo branch would drop the later rows from the results, and the existing cancellation test would still pass. Fix: add a cancellation test whose fixture has a method with two [Input] rows and a second method. Assert two Cancelled nodes with the uids of the first method's rows, no node for the second method, zero body runs, and one CleanUpOnce. Reflection order decides which method is first, so take the expected rows from DiscoverTestCases. Recurrence: that test.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/122-decide-once-whether-each-test-runs-is-skipped-or-is-rejected/work.md:29

Opportunity. The recorded test run does not cover all of the rewritten code. It lists filter-parity, runner-guards and cancellation only. The change also rewrote the SetupOnce failure fan-out and lazy SetupOnce (now per case in ExecuteCaseAsync), the CleanUpOnce block, and the bad-hook and case-predicate row selection. Those are covered by test-runner.setup-once.cs (SetupOnceFailure_Should_FanOutFailedAndSkipBodies, LazyAllSkip, ParameterizedInputs) and test-runner.input-identity.cs (BadSetupOnce_Should_FailEachInputRow, BadHook_Should_MatchDiscoveryForSkippedAndTaggedInputs, SelectedOrdinal_Should_RunOnlyThatRow). Trigger (produced): this task's How to validate record. Impact: a regression in those paths would first show in CI after the pull request opens. Fix: in the fix pass, run ./bin/dev test on those two files together with the updated cancellation file, and record the results under How to validate. Recurrence: none needed beyond the record; CI runs the suite.

## Reviewer summary

Round 1 review of task 122 at 7412492. I found no bugs. Two suggestions are open, so this goes back for a fix pass.

The change does what the card asks. PlanClass is the only place that decides Execute, Skip or Reject. DiscoverTestCases lists the plan and the class run switches over it. The old copies are gone: SelectReportedCases, EnumerateReportedCases, SelectCases, the three reporting branches, and the checks at the top of RunTestWithSinkAsync. I found no remaining source references to them.

I compared the old and new paths for class and method attribute rejection, tag misses and FilteredCount, bad hooks (including on skipped methods and empty classes), lazy SetupOnce, SetupOnce failure and cancellation, and CleanUpOnce. I found no regression. Case predicates now run before any test body, and work.md says so.

Open findings:
- M1: the new loop logic that reports every input row when SetupOnce is cancelled has no test with more than one row.
- M2: the recorded test run leaves out the setup-once and input-identity test files, which cover code this change rewrote.

The implementer's goal restatement matches the task, so I recorded no misread. I ran no build, tests or audit; this review rests on the diff and the recorded results. I added a short Review note under Results in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1 M2
