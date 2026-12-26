# Stop large runs from losing test spans

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- Yes. A test that a tag filter removes is left out of the results.

## Checklist

- [ ] **RR-run-artifacts-02:** A large, fast run loses about half of its test spans.

## What to do

- Raise the exporter's queue limit (`jaribu-telemetry.export.cs:123-127`), which is 2,048 spans today.
- task 121 can later remove most of the spans. The larger queue is still needed for suites with many fast tests.
- **Done when** a test sends more than 2,048 cases to `TelemetryListener` and all of them arrive.

## Findings

### RR-run-artifacts-02

- **Where:** `jaribu-telemetry.export.cs:123-127`; `test-runner.method-run.cs:154-159`
- **Fix:** stop sending a span for each test the filter removed, and put a skipped count on the class span.
  Raise the queue limit as well, for suites with many fast tests.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T8 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
