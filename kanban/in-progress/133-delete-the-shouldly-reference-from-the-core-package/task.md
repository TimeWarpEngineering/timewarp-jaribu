# Delete the Shouldly reference from the core package

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- Yes. The core package drops its reference to Shouldly.

## Checklist

- [ ] **RR-runner-11:** Evidence gap: core depends on Shouldly and never uses it.

## What to do

- **If yes:** delete `timewarp-jaribu.csproj:14`, and correct `readme.md:19` and `documentation/architecture.md:76`.
- **If no:** write the reason in the project file.

## Findings

### RR-runner-11

- **Where:** `timewarp-jaribu.csproj:14`
- **Fix:** delete the reference. If the owner wants to keep it, record the reason in that comment.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T45 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
