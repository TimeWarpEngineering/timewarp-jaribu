# Make the coverage relaunch a public call

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-run-artifacts-07:** Consumers copy the check for the coverage relaunch.
- [ ] **RR-run-artifacts-04:** Constructed: a runner started with `-c Release` is measured as Debug.

## What to do

- It returns the child's exit code, or null when the caller should carry on.
- Pass the current build configuration to the child, or state the limit in the readme. Only a runner started with
  `-c Release` needs this, and no org runner was found that does so.

## Findings

### RR-run-artifacts-07

- **Where:** `runfile-coverage.cs:170-200`
- **Fix:** make the relaunch a public call that returns the child's exit code, or null when the caller should
  carry on. Runners call it first, and both copies go away.

### RR-run-artifacts-04

- **Where:** `runfile-coverage.cs:86-90`, `:284-288`; `runfile-coverage.static.cs:258-266`
- **Fix:** pass the current build configuration to the child, or state the limit in the readme. Remove the
  property from `ci-test-suite.cs` if the runner does not need it.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T22 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
