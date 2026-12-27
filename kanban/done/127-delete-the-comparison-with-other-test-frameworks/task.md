# Delete the comparison with other test frameworks

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 095

## Decisions

- `dev framework-compare` is deleted.

## Checklist

- [x] **RR-benchmarks-06:** Evidence gap: is the framework comparison still needed? If not, delete about 2,000 lines.
- [x] **RR-benchmarks-02:** `dev framework-compare` cannot finish on .NET 11 and discards its results.
- [x] **RR-benchmarks-10:** Small faults in the report and leftover code.

## What to do

- Delete the files listed in RR-benchmarks-06, the BenchmarkDotNet half of the in-process project, and the packages that
  only they use. Keep `dev benchmark run`.
- Delete the generator's own search for the repository root (`generate-workloads.cs:92-112`).
- This makes RR-benchmarks-04, RR-benchmarks-07, and RR-benchmarks-08 moot.

## Findings

### RR-benchmarks-06

- **Where:** `endpoints/framework-compare-command.cs`; `endpoints/benchmark-*.cs`; `endpoints/working-set-sampler.cs`;
  `benchmarks/fixie/`; `benchmarks/tunit/`; `benchmarks/xunit/`; `benchmarks/jaribu/mtp/`;
  `benchmarks/generator/emit-fixie.cs`, `emit-tunit.cs`, `emit-xunit.cs`
- **Fix:** decide. Recommended: delete it. That also removes RR-benchmarks-02, RR-benchmarks-04, RR-benchmarks-07,
  RR-benchmarks-08, and most of RR-benchmarks-10. If it stays, record in the Design region who uses it.

### RR-benchmarks-02

- **Where:** `endpoints/benchmark-suite.cs:80-100`; `endpoints/benchmark-in-process.cs:65-79`;
  `Directory.Packages.props:35`
- **Fix:** delete the BenchmarkDotNet part. `dev benchmark run` already times the same six workloads without it.
  - Remove `benchmark-in-process.cs`, `InProcessFilters`, `AppendInProcess`, the `BenchmarkSwitcher` half of
    `in-process/program.cs`, the attributes on `JaribuRunnerBench`, and the package.
  - The only thing lost is allocated bytes per workload. If that is wanted, let `--metric` print it as well.
  - Version 0.16.0-preview.2 does contain a .NET 11 entry, but moving to it keeps two ways to time the same code.

### RR-benchmarks-10

- **Fix:** add "uncommitted changes" to the header and the time to the file name. Delete or correct the rest.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T38 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-27

```text
Resume note from the coordinator (CodeAlta session), 2026-12-27.
The blocker is already solved on master. origin/master of this repository now builds with TimeWarp.Amuru 3.0.0-beta.19, TimeWarp.Nuru.DevCli 4.0.0-beta.31 and TimeWarp.SourceGenerators 1.0.0-beta.24, with the needed edits for `WithFile`, the `Download` signature and TW0007 (`.editorconfig`: `severity = none` in the place of `excluded_files`).
Merge origin/master into this branch. In the conflicts take master's version of the package pins, the CLI code and the `.editorconfig`, and keep only this card's own change on top: the deleted framework comparison, and the package entries that only it used. Do not solve the package update a second time. Then run the build, the tests and the audit, remove the `## Blocked` section, commit, and go on.
```
