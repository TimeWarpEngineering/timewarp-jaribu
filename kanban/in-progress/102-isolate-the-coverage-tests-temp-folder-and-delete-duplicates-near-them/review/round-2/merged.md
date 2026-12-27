# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 637be58ec4973ba24020dd0ed7605f8623f1d05f..94ca29c26df45588b3bb378b4a9836b9a618ca32
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 1 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/timewarp-jaribu/single-file-tests/core/test-runner.durations.cs:3

Violation. The new #:include of slow-tests-report.cs made the multi-file CI runner compile that file twice and fail with CS2002 and TW0007. Fixed in 21254e1: multi-file-runners/Directory.Build.targets removes duplicate full paths from the Compile items before CoreCompile. No diagnostic is suppressed, both standalone includes stay, and the second JSON reader was not restored. work.md records the CI runner passing 276/276 with neither diagnostic, and artifacts/coverage/runfile and a 276-case durations file match that. The tree merged with origin/master also compiles (see M3).

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/102-isolate-the-coverage-tests-temp-folder-and-delete-duplicates-near-them/work.md:41

Opportunity. The recorded validation did not cover the multi-file CI runner or the MTP project. Fixed: work.md now has a 'Round 1 fixes' section with the exact command for each runner, 276/276 passed for both, and the coverage report paths. The reports and two 276-case durations files are present in artifacts/.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/timewarp-jaribu/multi-file-runners/Directory.Build.targets:4

Opportunity. This new file does nothing useful once the branch merges, and it duplicates a fix already on master. Trigger (produced): merging with origin/master d22a9ef. Commit cf574c9 (task 103) added tests/timewarp-jaribu/multi-file-runners/ci-runner/Directory.Build.targets, whose DeduplicateCiRunnerSources target does the same job. MSBuild imports only the nearest Directory.Build.targets, so the CI runner uses master's file and ignores this one. Master also deleted run-tests.cs, which leaves the MTP project as the only user, and a compile-item listing of that project on the merged tree shows 53 items and no duplicates. Impact: two targets for one job, one of them unused, in a task meant to delete duplicates. Its comment also suggests it protects the runners when it does not reach the CI runner. The build is not broken: the merged CI runner compiles with exit 0 and no CS2002. Targeted command, run on a scratch copy of the merged tree because the overriding file could have brought M1 back: `dotnet build tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs -p:ExperimentalFileBasedProgramEnableTransitiveDirectives=true`. Fix: merge origin/master into the task branch, delete tests/timewarp-jaribu/multi-file-runners/Directory.Build.targets, keep master's ci-runner target, then re-run the CI runner and the MTP project and update the Results text and records in work.md. Recurrence: none needed; master's target already covers the next shared include in the CI runner.

## Reviewer summary

Round 2 (general) confirms that M1 and M2 are fixed, and raises one new suggestion, M3, which needs a small fix pass.

M1: the fix adds tests/timewarp-jaribu/multi-file-runners/Directory.Build.targets, which removes duplicate source paths before compiling. No check was suppressed or weakened, and the second JSON reader was not restored.
M2: work.md now records runs of both multi-file runners, 276/276 each. Coverage reports and two durations files with 276 passed cases each are in artifacts/.

M3: while this branch was in progress, origin/master gained its own fix for the same problem (cf574c9, task 103), in ci-runner/Directory.Build.targets. MSBuild uses only the nearest such file, so after the merge the CI runner ignores this branch's file. Master also deleted run-tests.cs, and the MTP project has no duplicate sources, so nothing needs the file this branch adds. Fix: merge origin/master, delete this branch's Directory.Build.targets, and re-run the two runners.

The merge itself is safe: it has no text conflicts, and the merged CI runner compiles.

Commands I ran for the one suspected bug, that master's file would override this one and break the build, all on a scratch copy of the merged tree in /tmp:
- `dotnet build tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs -p:ExperimentalFileBasedProgramEnableTransitiveDirectives=true`: exit 0, no CS2002.
- A compile-item listing of that runner: slow-tests-report.cs and release-gate.cs are each listed twice before deduplication.
- A compile-item listing of the MTP project: 53 items, no duplicates.

I ran no full build, test suite, audit or hooks, and did not run the tests in the merged tree. I deleted the /tmp copy. A hook refused deletion of that compile's cached output, so it remains at ~/.local/share/dotnet/runfile/run-ci-tests-249e854416b789e60eed41a7b6d201528c3552388eb884ae4609a256425e49b3 and is safe to delete. I added a review disposition section to work.md and left it unstaged. I did not check for a pull request or CI result.

## Reviewer detail

fix pass needed for open findings M3
