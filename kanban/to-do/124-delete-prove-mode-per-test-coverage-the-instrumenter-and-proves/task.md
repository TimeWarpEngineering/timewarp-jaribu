# Delete prove mode, per-test coverage, the instrumenter, and `[Proves]`

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 123

This waits for the result of the task above. If prove mode finds weak tests worth fixing, ask Steven again before deleting it.

## Decisions

- Run prove mode once on this repository. Delete it if it finds no weak test worth fixing.

## Checklist

- [ ] **RR-tautology-07:** Nothing runs prove mode; run it in a gate or delete it.

## What to do

- Per-test coverage goes too, because it needs the instrumenter. Remove the four command-line options, the packed targets
  and instrumenter files, and the `tautology-fixture` project.
- Keep the analyzer and `[KnownTautology]`, which it reads.
- The review counted 974 `[Proves]` lines in five repositories. Each of those repositories deletes its own when it updates
  the package.
- This makes RR-tautology-01 to 05, RR-tautology-08, RR-tautology-09, and RR-testing-platform-06 moot.

## Findings

### RR-tautology-07

- **Fix:** choose one.
  1. **Run it:** a scheduled or pre-release job that proves this repository's suite, then ganda's. Fix
     RR-tautology-01 to 05 first, or its output will mislead. Task 039 recorded six tests that fail
     only in prove mode, so those need attention as well.
  2. **Delete it:** remove prove mode, the instrumenter, and `[Proves]`, and keep the analyzer, which
     runs in every build and needs none of this.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T34 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
