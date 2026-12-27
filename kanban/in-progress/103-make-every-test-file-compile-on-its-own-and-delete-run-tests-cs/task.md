# Make every test file compile on its own, and delete `run-tests.cs`

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-testing-platform-01:** Two MTP test files do not compile when run on their own.
- [ ] **RR-runner-tests-04:** Delete `run-tests.cs`, a second CI runner that nothing runs.

## What to do

- Build `mtp-node-identity.cs` and `mtp-review-cleanups.cs` alone first, to confirm the errors.
- Set the four opt-out properties once, in a `Directory.Build.props` under `single-file-tests/`. Delete the copy in
  `test-runner.tautology.cs`. Add the missing `#:include` for `ReleaseGate` to `mtp-review-cleanups.cs`.
- Delete `multi-file-runners/run-tests.cs`, its `InternalsVisibleTo` line, and its mentions in `agent.md` and
  `test-plan.md`. Point `agent.md` at `dev test`.
- Delete the property at `ci-test-suite.cs:77`. Leave `benchmark-measure.cs:194`, which nobody has checked.

## Findings

### RR-testing-platform-01

- **Where:** `mtp/mtp-node-identity.cs:1-3`; `mtp/mtp-review-cleanups.cs:1-3`, `:31`, `:206`
- **Fix:** add the four `#:property` lines to both files, and the `#:include` to
  `mtp-review-cleanups.cs`. Better, set the four properties once in a `Directory.Build.props` under
  `single-file-tests/` and delete the copy in `test-runner.tautology.cs`.

### RR-runner-tests-04

- **Where:** `multi-file-runners/run-tests.cs`; `timewarp-jaribu-testing-platform.csproj:30-31`;
  `agent.md:19-22`; `tests/timewarp-jaribu/test-plan.md:13`, `:18`; `mtp/mtp-node-identity.cs:12`
- **Fix:** delete the file, the grant, and the mentions. Point `agent.md` at `dev test`. Drop the property once CI
  uses the released SDK.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T10 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
