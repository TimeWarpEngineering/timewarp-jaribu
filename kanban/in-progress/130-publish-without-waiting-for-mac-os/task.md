# Publish without waiting for macOS

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- Yes. Packages are published without waiting for macOS, and its result is reported separately.

## Checklist

- [ ] **RR-build-release-04:** A missing macOS runner blocks publishing.

## What to do

- Run the macOS leg after publishing or on a schedule, with its own result. The ubuntu and Windows legs still block
  publishing.

## Findings

### RR-build-release-04

- **Where:** `.github/workflows/workflow.yml:55-63`, `:123-130`
- **Fix:** stop gating on macOS. Run that leg after publishing, or on a schedule, and let it report on its own.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T42 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
