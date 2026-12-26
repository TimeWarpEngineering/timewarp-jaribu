# Run prove mode once on this repository and record what it finds

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- Run prove mode once on this repository. Delete it if it finds no weak test worth fixing.

## Checklist

- [ ] **RR-tautology-07:** Nothing runs prove mode; run it in a gate or delete it.

## What to do

- Read the results with its known faults in mind. The first tests may be told to instrument a project that already is
  (RR-tautology-03). A claim on an interface member always looks unproven (RR-tautology-04). A test that asserts nothing
  counts as proved (RR-tautology-02). Task 039 also listed six tests that fail only in prove mode.
- **Done when** each unproven test is sorted into a weak test worth fixing or a fault of the tool. That list settles Q2.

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

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T33 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
