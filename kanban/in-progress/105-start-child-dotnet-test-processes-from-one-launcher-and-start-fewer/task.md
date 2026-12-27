# Start child `dotnet test` processes from one launcher, and start fewer

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 103

## Checklist

- [x] **RR-testing-platform-02:** `dev test --filter-tag Jaribu` breaks the MTP tests it selects.
- [x] **RR-testing-platform-09:** 30 `dotnet test` child processes per leg, many checking the same thing.

## What to do

- Use one launcher for the three MTP test files. It clears `JARIBU_FILTER_TAG` and `JARIBU_EXCLUDE_TAG` unless the call
  sets them, and gives each child a deadline.
- Build the validation project once per leg, then pass `--no-build`.
- Keep the harness's exact node tables. Delete the looser duplicates in `mtp-node-identity.cs`.
- **Done when** `dev test --filter-tag Jaribu` passes. Record the time before and after, because task 131 needs it.

## Findings

### RR-testing-platform-02

- **Where:** `mtp/mtp-node-identity.cs:412-441`; `mtp/mtp-validation-harness.cs:241-249`
- **Fix:** use one child launcher for all three files. It should clear both variables unless the call
  sets them, and apply the deadline. `mtp-tag-filter.cs:96-152` already does this. The same helper
  serves RR-testing-platform-09.

### RR-testing-platform-09

- **Where:** `mtp/mtp-node-identity.cs:185-387`; `mtp/mtp-tag-filter.cs:36-73`;
  `mtp/mtp-validation-harness.cs:85-146`
- **Fix:** build the validation project once per leg and pass `--no-build` after that. Keep the
  harness's exact node tables, and delete the looser duplicates in `mtp-node-identity.cs`. Share one
  launcher (RR-testing-platform-02).

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T12 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-27

```text
Resume note from the coordinator (CodeAlta session), 2026-12-27.
The scope expansion is approved: clear the inherited tag filters in the separate probe launcher `test-runner.durations.cs` as part of this card, in the same way as the rest of the change. Keep it to that. Merge origin/master first if it has moved, rerun `./bin/dev test --filter-tag Jaribu` and the usual gates, remove the `## Blocked` section, commit, and go on.
```
