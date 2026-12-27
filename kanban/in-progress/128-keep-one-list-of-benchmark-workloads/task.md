# Keep one list of benchmark workloads

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 127

## Decisions

- `dev framework-compare` is deleted.

## Checklist

- [ ] **RR-benchmarks-09:** The six workloads are described in many places; keep one list.

## What to do

- Put the class name on `WorkloadSpec`, and let the generator and the dev CLI read that list. Delete the copies and
  `manifest.txt`. The task is smaller after task 127.

## Findings

### RR-benchmarks-09

- **Where:** `benchmarks/generator/workload-spec.cs:31-39`; `endpoints/benchmark-model.cs:14`, `:46-54`, `:65-73`;
  `in-process/jaribu-runner-bench.cs:18-51`; `in-process/metric-sample.cs:41`, `:70-79`;
  `tools/dev-cli/benchmarks/jaribu-benchmarks.cs:29-34`; `ClassName` in the four `emit-*.cs` files
- **Fix:** put the class name on `WorkloadSpec`. Let the generator write the in-process table, since it already runs
  before that build. Let the dev CLI include `workload-spec.cs` and loop over it. Then delete the copies, the
  manifest, and its two readers.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T40 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
