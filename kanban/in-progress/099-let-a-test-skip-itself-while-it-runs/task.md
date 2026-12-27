# Let a test skip itself while it runs

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 098

## Checklist

- [ ] **RR-runner-09:** Runtime skip; `TestSkipped` prints SKIPPED and the test passes.

## What to do

- Add `TestRunner.Skip(reason)`, which ends the test as Skipped through the outcome from task 098.
- Delete `TestHelpers.TestSkipped`. It prints SKIPPED while the test passes.
- **Done when** a test that skips itself counts as Skipped in the node, the totals, and the durations record.

## Findings

### RR-runner-09

- **Where:** `test-helpers.cs:39-43`
- **Fix:** add a runtime skip, such as `TestRunner.Skip(reason)`, which throws a type the outcome
  mapping turns into Skipped. Move the seven amuru sites to it and delete `TestSkipped`.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T5 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
