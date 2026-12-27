# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 637be58ec4973ba24020dd0ed7605f8623f1d05f..94ca29c26df45588b3bb378b4a9836b9a618ca32
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/timewarp-jaribu/single-file-tests/core/test-runner.durations.cs:3

Violation. The new #:include of slow-tests-report.cs made the multi-file CI runner compile that file twice and fail with CS2002 and TW0007. Fixed in 21254e1: multi-file-runners/Directory.Build.targets removes duplicate full paths from the Compile items before CoreCompile. No diagnostic is suppressed, both standalone includes stay, and the second JSON reader was not restored. work.md records the CI runner passing 276/276 with neither diagnostic, and artifacts/coverage/runfile and a 276-case durations file match that. The tree merged with origin/master also compiles (see M3).

### M2 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/102-isolate-the-coverage-tests-temp-folder-and-delete-duplicates-near-them/work.md:41

Opportunity. The recorded validation did not cover the multi-file CI runner or the MTP project. Fixed: work.md now has a 'Round 1 fixes' section with the exact command for each runner, 276/276 passed for both, and the coverage report paths. The reports and two 276-case durations files are present in artifacts/.

### M3 — Severity: suggestion — Status: open

- Location: tests/timewarp-jaribu/multi-file-runners/Directory.Build.targets:4

Opportunity. This new file does nothing useful once the branch merges, and it duplicates a fix already on master. Trigger (produced): merging with origin/master d22a9ef. Commit cf574c9 (task 103) added tests/timewarp-jaribu/multi-file-runners/ci-runner/Directory.Build.targets, whose DeduplicateCiRunnerSources target does the same job. MSBuild imports only the nearest Directory.Build.targets, so the CI runner uses master's file and ignores this one. Master also deleted run-tests.cs, which leaves the MTP project as the only user, and a compile-item listing of that project on the merged tree shows 53 items and no duplicates. Impact: two targets for one job, one of them unused, in a task meant to delete duplicates. Its comment also suggests it protects the runners when it does not reach the CI runner. The build is not broken: the merged CI runner compiles with exit 0 and no CS2002. Targeted command, run on a scratch copy of the merged tree because the overriding file could have brought M1 back: `dotnet build tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs -p:ExperimentalFileBasedProgramEnableTransitiveDirectives=true`. Fix: merge origin/master into the task branch, delete tests/timewarp-jaribu/multi-file-runners/Directory.Build.targets, keep master's ci-runner target, then re-run the CI runner and the MTP project and update the Results text and records in work.md. Recurrence: none needed; master's target already covers the next shared include in the CI runner.

## Reviewer notes

Reviewed the fix commit 21254e1 against M1 and M2, the updated Results record, and how the branch combines with current origin/master (d22a9ef). I also re-read the product diff. The goal restatement still matches the task, and I found no misread.

Fix delta: the new target runs before CoreCompile, compares full paths, and replaces the Compile items with the unique set. No Directory.Build.targets existed higher in the tree, so it hides nothing on this branch. It fixes the cause without silencing CS2002 or TW0007. M1 is fixed.

Record: both runner commands and their results are in work.md, and the files in artifacts/ are consistent with them. M2 is fixed.

Merge with master: there are no text conflicts, and no caller of the deleted telemetry methods or the shared fake-dotnet folder remains. Master now has its own deduplication target in ci-runner/, which takes precedence over this one. The merged CI runner compiles, but the file this branch adds is left with no useful effect (M3).

Conclusion: the behavior is correct on the branch, and the merged CI runner compiles. One redundant file should be deleted after merging master.
