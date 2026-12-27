# Let the standalone runner read command-line options

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 109

## Checklist

- [ ] **RR-x-04:** The standalone runner cannot read command-line options; timewarp-ganda parses them in 19 places.

## What to do

- Add an entry point that takes the program's arguments and builds `TestRunOptions`. Use the option names of the MTP
  adapter, including `--exclude-tag` and repeated options.
- **Done when** `JARIBU_FILTER_TAG=ci,smoke` selects both tags through the new entry point.

## Findings

### RR-x-04

- **Where:** `test-runner.summary.cs:85-95`; in timewarp-ganda, `tests/*/Program.cs`
- **Fix:** add an entry point that takes the program's arguments and builds the `TestRunOptions` of RR-runner-07. Use
  the adapter's option names. Then replace the 19 copies with that call (work in timewarp-ganda).

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T17 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
