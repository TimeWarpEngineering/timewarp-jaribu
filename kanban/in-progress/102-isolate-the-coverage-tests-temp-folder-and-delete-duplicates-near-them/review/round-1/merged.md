# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b1f0c6d39e7f2df2524b2236ee61580eb9ed7895..637be58ec4973ba24020dd0ed7605f8623f1d05f
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-jaribu/single-file-tests/core/test-runner.durations.cs:3

Violation. The new `#:include ../../../../tools/dev-cli/endpoints/slow-tests-report.cs` breaks the multi-file CI runner. Trigger (produced): compiling tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs, which `dev test` and the CI workflow run first through CiTestSuite. ci-safe-tests.props lists both test-runner.durations.cs and slow-tests.report.cs, and slow-tests.report.cs:3 already includes the same file, so the Compile item appears twice. run-tests.cs imports the same list and should be affected too. Result: `warning CS2002: Source file '.../slow-tests-report.cs' specified multiple times`, then `test-runner.runfile-coverage.deterministic.cs(18,1): error TW0007: Move 'System.Xml.Linq' to 'global-usings.cs'`, exit 1. I did not establish why the duplicate makes TW0007 fire in that file, but the cause is isolated: base b1f0c6d39 compiles with exit 0, HEAD exits 1, and HEAD with only this include line removed exits 0. Targeted command, run for this one suspected bug: `dotnet build tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs`, also with CI's `-p:ExperimentalFileBasedProgramEnableTransitiveDirectives=true`. Impact: the CI-safe suite does not compile, so no test in it runs. Fix: keep SlowTestReport.Read and the include (the standalone runfile needs it), and make the multi-file runners compile each source once. One fix I checked compiles with exit 0 and no CS2002: add tests/timewarp-jaribu/multi-file-runners/Directory.Build.targets with a target before CoreCompile that runs RemoveDuplicates over `@(Compile->'%(FullPath)')` and replaces the Compile items with the result. Do not suppress TW0007 or CS2002, and do not restore the second JSON reader. Recurrence: that target prevents the same break the next time two listed tests include one helper.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/102-isolate-the-coverage-tests-temp-folder-and-delete-duplicates-near-them/work.md:38

Opportunity. The recorded validation does not cover how CI compiles the changed tests. Trigger (produced): `### How to validate` records `./bin/dev build`, the two test files run standalone, and the audit. It shows no compile or run of the multi-file ci-runner or the MTP project, although both changed test files are in ci-safe-tests.props. Impact: the record reads as passing while the CI runner does not compile (M1). Fix: after fixing M1, run the multi-file ci-runner and the MTP project (the two targets of a plain `./bin/dev test`) and record the commands and results in work.md. Recurrence: none beyond the existing `dev test` and CI targets.

## Reviewer summary

Round 1 (general) found one bug that blocks this change, plus one gap in the recorded validation. The three requested changes are otherwise correct and match the task, and I found no misread in the goal restatement.

The bug (M1): test-runner.durations.cs now has a #:include of slow-tests-report.cs, and slow-tests.report.cs already includes the same file. Each file works on its own. The multi-file CI runner (run-ci-tests.cs) compiles both, so it gets the source file twice and no longer compiles. That runner is the first target of dev test and of the CI workflow, so both would fail.

The gap (M2): the recorded results cover only the two standalone runfiles, dev build and the audit. None of the recorded commands is shown compiling the multi-file runner, so the failure was not seen.

Commands I ran, all for this one suspected bug:
- A compile-item listing of ci-runner/run-ci-tests.cs in the worktree showed slow-tests-report.cs twice.
- `dotnet build tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs` in the worktree failed.
- The same single-runner compile in scratch copies under /tmp: base b1f0c6d39 passed, HEAD failed, HEAD without the new include line passed, and HEAD with a de-duplicating build target passed. HEAD also failed with the transitive-directives property that CI passes.

I ran no full build, test suite, audit or hooks, and I did not run the tests in the compiled runner. I deleted the scratch copies. The worktree compile refreshed git-ignored bin, obj and artifacts/packages output; no tracked file changed.

There is no pull request for this branch yet, so there is no CI result for it.

## Reviewer detail

fix pass needed for open findings M1, M2
