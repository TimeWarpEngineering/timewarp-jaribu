# Add `RegisterTests(Type)` and one shared collecting sink

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-runner-tests-08:** Add `RegisterTests(Type)` and one shared collecting sink.

## What to do

- Let the generic form call the new overload.
- Put one collecting sink and one "run with an isolated registry" helper in a shared test file. Each test file that uses
  them must include that file, so that it still runs alone (task 103).

## Findings

### RR-runner-tests-08

- **Where:** `source/timewarp-jaribu/test-runner.registration.cs:9`; `core/test-runner.cancellation.cs:260-265`;
  `core/test-runner.runner-guards.cs:90`; `core/test-runner.silent-no-ops.cs:308`;
  `output/test-runner.diagnostic-terminal.cs:139`; `api/test-runner.multi-class-registration.cs:191-208`
- **Fix:** add `RegisterTests(Type)` and let the generic form call it. Put one collecting sink and one "run with an
  isolated registry" helper in a shared test file. That file must also be included by each runfile that uses it,
  so that single files still run alone.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T18 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
