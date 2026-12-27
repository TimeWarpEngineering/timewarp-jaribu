# Warn about tests on a base class that do not run

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- No. Tests on a base class do not run in the classes that inherit from it, but Jaribu warns about them.

## Checklist

- [ ] **RR-runner-13:** Evidence gap: inherited tests and unpaired `CleanUpOnce` are ignored silently.

## What to do

- **If yes:** discover them. **If no:** report them as near-misses. Record the answer in `test-runner.discovery.cs`.
- Also warn about a class that has `CleanUpOnce` but no `SetupOnce`, because its cleanup never runs. This part needs no
  answer and can be filed alone.

## Findings

### RR-runner-13

- **Where:** `test-runner.discovery.cs:13-20`; `test-runner.diagnostics.cs:48`;
  `test-runner.class-run.cs:328`; `test-runner.hooks.cs:364-367`
- **Fix:** decide the first question and record it in `test-runner.discovery.cs`. Then report both
  shapes as near-misses, which `strictSignatures` already turns into errors.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T48 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
