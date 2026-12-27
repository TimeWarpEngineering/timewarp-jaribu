# Measure whether the `[Input]` order decoder changes anything

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-runner-12:** `[Input]` order decoder may be redundant (hypothesis).

## What to do

- For every method with two or more `[Input]` rows, in this repository and in timewarp-ganda, compare the order from
  reflection with the decoded order.
- If they never differ, delete `input-row-order.cs` and `input-attribute-blob.cs`, and keep a test of the source order. If
  they do differ, keep the decoder and share one metadata reader per module.

## Findings

### RR-runner-12

- **Where:** `input-row-order.cs:35-144`; `input-attribute-blob.cs`
- **Fix:** if they never differ, delete both files and keep a test that asserts source order, so a
  runtime change is caught. If they do differ, keep the decoder and share one metadata reader per
  module.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T29 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
