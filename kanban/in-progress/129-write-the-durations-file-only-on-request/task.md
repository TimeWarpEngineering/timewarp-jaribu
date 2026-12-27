# Write the durations file only on request

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- Yes. The durations file is written only when `JARIBU_DURATIONS_PATH` is set.

## Checklist

- [ ] **RR-run-artifacts-05:** Write the durations file only when something asks for it.
- [ ] **RR-run-artifacts-09:** Small duplicates and leftovers to delete.
- [ ] **RR-benchmarks-03:** `startup` and `fixtures` benchmarks mostly measure file writes and span export.

## What to do

- **If yes:** write it only when `JARIBU_DURATIONS_PATH` is set. Delete `JARIBU_DURATIONS`, the default path, and
  `OptOut`. The benchmarks then need no opt-out, so delete the one from task 095.
- **If no:** keep only the newest few files, and leave out rows for tests that a filter removed. Keep the opt-out from task 095 in
  the benchmarks. Use one on/off parser for durations and coverage, so that `JARIBU_DURATIONS=false` works.

## Findings

### RR-run-artifacts-05

- **Where:** `jaribu-durations.cs:38-60`, `:221-235`, `:264-313`
- **Fix:** write only when `JARIBU_DURATIONS_PATH` is set. That removes `JARIBU_DURATIONS`, the default path,
  and `OptOut`. Leave out rows for tests the filter removed. If the default must stay, keep only the newest
  few files.

### RR-run-artifacts-09


### RR-benchmarks-03

- **Where:** `in-process/metric-sample.cs:59-62`, `:72`, `:77`; `in-process/jaribu-runner-bench.cs:40-45`, `:60`;
  `endpoints/benchmark-measure.cs:275-295`
- **Fix:** at the start of `in-process/program.cs`, set `JARIBU_DURATIONS=0` and clear `OTEL_EXPORTER_OTLP_ENDPOINT`.
  Clear the endpoint for launched hosts in `benchmark-measure.cs` as well. RR-run-artifacts-05 (write the file only
  when asked) removes the durations half at its source.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T41 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
