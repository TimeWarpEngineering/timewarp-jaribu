# Make `dev benchmark run` compile, and stop it exporting spans

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- Yes. The durations file is written only when `JARIBU_DURATIONS_PATH` is set.

## Checklist

- [ ] **RR-benchmarks-01:** `dev benchmark run` fails for all six names; its project does not compile.
- [ ] **RR-benchmarks-03:** `startup` and `fixtures` benchmarks mostly measure file writes and span export.

## What to do

- Rename the lambda parameter `bench` to `jaribuRunnerBench` in
  `benchmarks/jaribu/in-process/metric-sample.cs:72-77`.
- At the start of `benchmarks/jaribu/in-process/program.cs`, clear `OTEL_EXPORTER_OTLP_ENDPOINT`.
- The benchmarks also time the durations file. If Q5 is yes, task 129 removes that. Until then, set
  `JARIBU_DURATIONS=0` in the same place.
- **Done when** `dev benchmark run` completes for all six names. A `--base` commit from 286b71bc8 up to this fix still
  fails, because the base side is built from its own files.

## Findings

### RR-benchmarks-01

- **Where:** `in-process/metric-sample.cs:72-77`
- **Fix:** rename the parameter to `jaribuRunnerBench`. A `--base` commit from 286b71bc8 up to the fix will still
  fail, because the base side is built from its own files.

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

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T1 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
