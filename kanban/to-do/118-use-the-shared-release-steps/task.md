# Use the shared release steps

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 115
- TimeWarpEngineering/timewarp-nuru#647

This waits for the next release of `TimeWarp.Nuru.DevCli`, which has the shared release pipeline (TimeWarpEngineering/timewarp-nuru#647). Steven decides about releases.

## Checklist

- [ ] **RR-build-release-06:** Sixteen repositories each keep a copy of the release steps.

## What to do

- Delete the local copies. Keep this repository's own checks: its two package ids, and that no released library exposes
  its internals.

## Findings

### RR-build-release-06

- **Where:** `release-promotion.cs:19-134`; `workflow-command.cs:162-246`; `incoming-trace-context.cs`
- **Fix:** move the promotion steps and the trace helper into DevCli (work in timewarp-nuru). Each repository
  keeps only its own checks. Here those are the two package ids and the internals check.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T28 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
