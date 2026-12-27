# Delete the nightly benchmark job

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 104

## Decisions

- Yes. The nightly benchmark job is deleted once pull requests build the benchmark projects.

## Checklist

- [ ] **RR-benchmarks-05:** Replace the nightly benchmark job with a pull-request build of the benchmark projects.

## What to do

- Delete `.github/workflows/benchmark.yml` and its SDK script, after task 104 builds the benchmarks on pull requests.

## Findings

### RR-benchmarks-05

- **Where:** `.github/workflows/benchmark.yml:6-9`, `:82-89`; `timewarp-jaribu.slnx`; `benchmarks/readme.md:43`
- **Fix:** build the in-process project, and any host project that stays, in the pull-request workflow. The
  in-process build took 13 seconds here. Then delete `benchmark.yml` with its SDK pinning script.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.
- The review counted 30 failures in 42 nightly runs.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T44 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
