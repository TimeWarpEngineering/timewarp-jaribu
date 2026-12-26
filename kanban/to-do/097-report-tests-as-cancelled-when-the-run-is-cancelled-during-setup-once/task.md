# Report tests as Cancelled when the run is cancelled during `SetupOnce`

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-runner-02:** Cancel during `SetupOnce` reports no node, and stats say success.

## What to do

- At `test-runner.method-run.cs:69-73`, report the method's selected cases as Cancelled through
  `ReportCasesFailedDueToHookAsync`. `Success` then becomes false by itself. Do not add a `Cancelled` field.
- Keep the separate token checks. They cover a cancel before any case is selected, or between methods.
- **Done when** `SetupOnce_Should_SkipBodiesAndStillCleanUpOnce` also asserts the Cancelled results and
  `Success == false`, using a collecting sink.

## Findings

### RR-runner-02

- **Where:** `test-runner.method-run.cs:69-73`; `test-runner.hooks.cs:387-392`;
  `test-runner.class-run.cs:319-323`, `:376-391`; `test-run-stats.cs:19`
- **Fix:** report the method's selected cases as Cancelled through `ReportCasesFailedDueToHookAsync`. `Cancelled` already
  counts as failing, so `Success` becomes false. Do not add a `Cancelled` field.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T3 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
