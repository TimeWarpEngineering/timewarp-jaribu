# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d23227fa7a9ef0b7def46614c956f1d2e6b6da88..74124922adbe48f4e95eb110523132d28a1cfb08
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-jaribu/test-runner.class-run.cs:148

Opportunity. The one piece of new control flow in the run loop has no test. When SetupOnce is cancelled, cancelledSetupMethodInfo keeps the loop going past the fired token so every selected row of that method is reported Cancelled, then stops at the next method. The Design region states this rule. Trigger (produced): the caller token fires during SetupOnce and the first executing method has two or more [Input] rows. The only SetupOnce cancellation fixture, SetupOnceHoldFixture (test-runner.cancellation.fixtures.cs:122), has one method with no inputs. Impact: deleting the cancelledSetupMethodInfo branch would drop the later rows from the results, and the existing cancellation test would still pass. Fix: add a cancellation test whose fixture has a method with two [Input] rows and a second method. Assert two Cancelled nodes with the uids of the first method's rows, no node for the second method, zero body runs, and one CleanUpOnce. Reflection order decides which method is first, so take the expected rows from DiscoverTestCases. Recurrence: that test.

### M2 — Severity: suggestion — Status: open

- Location: kanban/in-progress/122-decide-once-whether-each-test-runs-is-skipped-or-is-rejected/work.md:29

Opportunity. The recorded test run does not cover all of the rewritten code. It lists filter-parity, runner-guards and cancellation only. The change also rewrote the SetupOnce failure fan-out and lazy SetupOnce (now per case in ExecuteCaseAsync), the CleanUpOnce block, and the bad-hook and case-predicate row selection. Those are covered by test-runner.setup-once.cs (SetupOnceFailure_Should_FanOutFailedAndSkipBodies, LazyAllSkip, ParameterizedInputs) and test-runner.input-identity.cs (BadSetupOnce_Should_FailEachInputRow, BadHook_Should_MatchDiscoveryForSkippedAndTaggedInputs, SelectedOrdinal_Should_RunOnlyThatRow). Trigger (produced): this task's How to validate record. Impact: a regression in those paths would first show in CI after the pull request opens. Fix: in the fix pass, run ./bin/dev test on those two files together with the updated cancellation file, and record the results under How to validate. Recurrence: none needed beyond the record; CI runs the suite.

## Reviewer notes

Reviewed the full source and test diff from d23227f to 7412492 against the task and the goal restatement, comparing old and new code for each path.

Plan: PlannedCase is a closed record with ExecuteCase, SkipCase and RejectCase, and the run's switch has no default arm. Attribute rejection still wins over tag misses and bad hooks. A bad hook still wins over Skip and keeps the single method-level node. FilteredCount still counts once per method and stays zero with no tag filter or with a rejected class. The predicate that tolerates attribute exceptions is still used only for rejected cases.

Run: the HookSignature node for an empty class keeps its conditions. SetupOnce stays lazy because only ExecuteCase reaches it. A SetupOnce failure still reports every row. CleanUpOnce runs only when SetupOnce was entered. Telemetry and duration records match the old reporting for skipped, rejected and hook-failed cases.

Intentional behavior change: case predicates now run during planning, before any body, and discovery plans eagerly when called. work.md records the predicate timing.

Deletions: the duplicated selection and reporting helpers are gone with no source references left. TryRejectClass is still used by RunSingleTestAsync. I searched the readme, architecture, agent, skill and test-plan docs for discovery, predicate, SetupOnce and cancellation text and saw no statement this change makes wrong.

Conclusion: no correctness defect found. Two suggestions are open: a missing multi-row SetupOnce cancellation test (M1) and a recorded test run that leaves out two relevant files (M2). No targeted command was run.
