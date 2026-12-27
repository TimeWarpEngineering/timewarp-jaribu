# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 574c0361db1154f5a5f717e4c1a40b80756755c0..713c54cc373762424b3dc7ece83500db006ab00e
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: source/timewarp-jaribu/test-runner.method-run.cs:75

Opportunity. The message "Cancelled during SetupOnce" can name a hook that did not run. Trigger: EnsureSetupOnceAsync also returns true when the class has no SetupOnce, or it already ran, and the token fires between the check at line 38 and the call at line 69 (while inputs expand or the case predicate runs). Impact: only the diagnostic text is wrong; the Cancelled state, FailedCount and exit code are correct. Fix: use the neutral text "Cancelled", as CancelledNode does. Recurrence: a test that cancels from a case predicate on a class with no SetupOnce. Wontfix: the window is very small and only wording is affected, so it does not hold the task.

## Reviewer notes

Reviewed the product diff in test-runner.method-run.cs and test-runner.cancellation.cs against the card and the implementer's restatement, plus the code it reaches: EnsureSetupOnceAsync, ReportCasesFailedDueToHookAsync, the class-run loop and its CleanUpOnce finally block, TestRunStats, the durations and telemetry recording, and the Cancelled mapping in the Testing Platform sink. Every path where SetupOnce is cancelled now yields one Cancelled node per selected case of the current method. The class loop then stops, CleanUpOnce still runs once, and Success is false through the existing failing-state count. The between-method and pre-selection token checks are unchanged, and no Cancelled field was added. The test change strengthens the check: it replaces an exit-code assertion with state, count and success assertions, and MidRun_Should_ExitNonZero still covers the exit code of a cancelled run. The recorded results cover the changed test file, but no full suite run is recorded. One wording nit was recorded as wontfix. No bugs found.
