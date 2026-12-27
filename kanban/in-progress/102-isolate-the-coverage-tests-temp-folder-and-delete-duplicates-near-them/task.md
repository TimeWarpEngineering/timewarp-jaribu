# Isolate the coverage tests' temp folder, and delete duplicates near them

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-run-artifacts-03:** Coverage tests share one fixed temp folder across runs.
- [ ] **RR-run-artifacts-09:** Small duplicates and leftovers to delete.

## What to do

- Give each process its own folder in `test-runner.runfile-coverage.fake-dotnet.cs:22-39`, and delete it afterwards. Two
  worktrees that test at the same time share one folder today.
- Read the durations file in tests with `SlowTestReport.Read`, and delete the second reader in
  `test-runner.durations.cs`. Delete the temp files that those tests leave behind.
- Delete the two pass-through methods at `jaribu-telemetry.cs:275-283`.
- The on/off parsing in RR-run-artifacts-09 belongs to task 129.

## Findings

### RR-run-artifacts-03

- **Where:** `test-runner.runfile-coverage.fake-dotnet.cs:22-39`
- **Fix:** use a new folder per process, as `ProbeRun` and `ManifestWorkspace` already do, and delete it after.

### RR-run-artifacts-09


## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T9 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
