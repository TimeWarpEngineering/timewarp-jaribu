# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8456db3796d988d049276296a75e38ab985efecd..e29fbeba323b558573a6e873d45369afb2979c4e
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tools/dev-cli/endpoints/slow-tests-command.cs:144

Opportunity. The missing-file hint is stale after this change. Lines 144 and 164 both print "No durations file in <directory>. Run tests, or pass --file." Trigger (produced): in a checkout with no recorded file, run one test runfile directly, or use `dev test <file>`, which goes through JaribuDevTestRunner and not CiTestSuite, the only place in this repo that sets the path. Then run `dev slow-tests`. Impact: the run writes no file because JARIBU_DURATIONS_PATH is unset, so following the hint returns the same message. Before this change the default path made the hint true for runs from the repository root. Fix: say what now produces the file, for example "Run the full dev test suite, set JARIBU_DURATIONS_PATH, or pass --file.", and build the message once so the two branches cannot drift. Recurrence: one shared message for both branches; no analyzer is warranted.

## Reviewer notes

Reviewed the full diff against the task, the goal restatement, and the original RR-run-artifacts-05, RR-run-artifacts-09 and RR-benchmarks-03 findings from task 094.

Collection lifecycle: BeginOuter runs only at run depth 0, so dropping the old null guard cannot replace an outer session. Every EnterClass call follows EnterRun, so no path needs the session that EnterClass used to create. With no session, EnterClass skips the depth increment and ExitClass returns at depth 0, so the pair stays balanced. Record returns before building a row. Nested and concurrent inner runs still see the outer session at depth 2 and stay out of the file.

Path handling: directory, trailing-separator and file destinations behave as before, and path errors are still caught and traced.

Filtered rows: PlanClass drops tag, method and case misses before any case is reported, so they get no row. The new exclude-tag test covers the tag case and checks that a skipped case is still recorded.

RR-run-artifacts-09: the pass-through methods and the second JSON reader were already gone, the test workspace is disposable, and the durations on/off parser is deleted.

Benchmarks: the opt-out is removed, and both the in-process program and the launched hosts clear OTEL_EXPORTER_OTLP_ENDPOINT.

Consumers: CiTestSuite sets the path on both legs, and timewarp-ganda sets it for its own Jaribu jobs. The removed default is an intentional break.

Tests: replacing the default-path and opt-out tests follows the stated contract change and is not a weakened check. The recorded results cover the changed behavior.

Conclusion: no bugs. One suggestion, M1, for the stale dev slow-tests hint.
