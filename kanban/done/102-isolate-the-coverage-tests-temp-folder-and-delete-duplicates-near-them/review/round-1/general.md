# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b1f0c6d39e7f2df2524b2236ee61580eb9ed7895..637be58ec4973ba24020dd0ed7605f8623f1d05f
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/timewarp-jaribu/single-file-tests/core/test-runner.durations.cs:3

Violation. The new `#:include ../../../../tools/dev-cli/endpoints/slow-tests-report.cs` breaks the multi-file CI runner. Trigger (produced): compiling tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs, which `dev test` and the CI workflow run first through CiTestSuite. ci-safe-tests.props lists both test-runner.durations.cs and slow-tests.report.cs, and slow-tests.report.cs:3 already includes the same file, so the Compile item appears twice. run-tests.cs imports the same list and should be affected too. Result: `warning CS2002: Source file '.../slow-tests-report.cs' specified multiple times`, then `test-runner.runfile-coverage.deterministic.cs(18,1): error TW0007: Move 'System.Xml.Linq' to 'global-usings.cs'`, exit 1. I did not establish why the duplicate makes TW0007 fire in that file, but the cause is isolated: base b1f0c6d39 compiles with exit 0, HEAD exits 1, and HEAD with only this include line removed exits 0. Targeted command, run for this one suspected bug: `dotnet build tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs`, also with CI's `-p:ExperimentalFileBasedProgramEnableTransitiveDirectives=true`. Impact: the CI-safe suite does not compile, so no test in it runs. Fix: keep SlowTestReport.Read and the include (the standalone runfile needs it), and make the multi-file runners compile each source once. One fix I checked compiles with exit 0 and no CS2002: add tests/timewarp-jaribu/multi-file-runners/Directory.Build.targets with a target before CoreCompile that runs RemoveDuplicates over `@(Compile->'%(FullPath)')` and replaces the Compile items with the result. Do not suppress TW0007 or CS2002, and do not restore the second JSON reader. Recurrence: that target prevents the same break the next time two listed tests include one helper.

### M2 — Severity: suggestion — Status: open

- Location: kanban/in-progress/102-isolate-the-coverage-tests-temp-folder-and-delete-duplicates-near-them/work.md:38

Opportunity. The recorded validation does not cover how CI compiles the changed tests. Trigger (produced): `### How to validate` records `./bin/dev build`, the two test files run standalone, and the audit. It shows no compile or run of the multi-file ci-runner or the MTP project, although both changed test files are in ci-safe-tests.props. Impact: the record reads as passing while the CI runner does not compile (M1). Fix: after fixing M1, run the multi-file ci-runner and the MTP project (the two targets of a plain `./bin/dev test`) and record the commands and results in work.md. Recurrence: none beyond the existing `dev test` and CI targets.

## Reviewer notes

Reviewed the full product diff from origin/master to HEAD against task.md, the goal restatement, the original RR-run-artifacts-03 and -09 findings, and the recorded results. The restatement matches the task.

Fake dotnet folder: each manifest probe now links or copies the fake inside its own ManifestWorkspace root, which has a unique name and is deleted on dispose. This is narrower than the per-process folder the card asked for and meets its purpose: concurrent worktrees no longer share /tmp/jaribu-fake-dotnet. The FakeDotnetDirectory static is gone with no remaining references, and removing the delete-before-link step is safe because the folder is always new.

Durations tests: all five tests use a disposable workspace, the second JSON reader and its record type are gone, and SlowTestReport.Read reads the real file. The assertions are preserved, including the runtime-skip checks merged from master. No check was weakened.

Telemetry: the two pass-through methods are deleted, the real methods are now internal under the names jaribu-durations.cs already calls, and no caller is left on the old names. The on/off parsing was correctly left for task 129.

Conclusion: the changes are correct in isolation, but the new include makes the shared CI runner compile one source twice and fail (M1), and the recorded validation did not exercise that runner (M2).
