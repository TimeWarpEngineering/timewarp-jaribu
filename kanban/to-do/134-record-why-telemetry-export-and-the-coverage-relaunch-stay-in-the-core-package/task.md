# Record why telemetry export and the coverage relaunch stay in the core package

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 114

## Decisions

- No. The telemetry exporter and Amuru stay in the core package, and the reason is written down.

## Checklist

- [ ] **RR-run-artifacts-08:** Evidence gap: every consumer receives the exporter and the process library.

## What to do

- **If yes:** move them to a separate package. The release gate allows exactly two packages today, so it changes too.
- **If no:** write the reason in the project file.

## Findings

### RR-run-artifacts-08

- **Where:** `timewarp-jaribu.csproj:12-16`

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T46 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
