## Goal (implementer restatement)

- Delete the comparison with other test frameworks.
- RR-benchmarks-06 — Delete `dev framework-compare`, `endpoints/benchmark-*.cs`, `working-set-sampler.cs`, the Fixie, TUnit, xUnit and Jaribu MTP hosts, their emitters and the packages only they use.
- RR-benchmarks-02 — Remove `benchmark-in-process.cs`, `InProcessFilters`, `AppendInProcess`, the `BenchmarkSwitcher` half of `in-process/program.cs`, the attributes on `JaribuRunnerBench`, and the package.
- Keep `dev benchmark run` and the same six workloads.
- RR-benchmarks-10 — Add "uncommitted changes" to the header and the time to the file name. Delete or correct the rest.
- Delete the generator's own search for the repository root (`generate-workloads.cs:92-112`).
- This makes RR-benchmarks-04, RR-benchmarks-07, and RR-benchmarks-08 moot.
- Check that each place still looks as described before changing it. Change only what this card names. Stop before a release.
- Resume with the package compatibility fixes already on master, keep the deleted framework comparison and its package removals, and run the build, tests and audit.

- Resolve the verify conflicts against origin/master, retain upstream deletions and package pins, and test the affected paths.

## Session

- 2026-12-27 — Verify fix pass against de84987f9. Retained the upstream removal of the nightly benchmark workflow, Mono.Cecil and the old tautology fixture. Removed the comparison endpoints including their upstream edits.

- 2026-12-27 — Implementer in the task 127 claim. Checked the current endpoints, generator, project and package references against the findings from task 094.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-27T09:24:00Z
- 2026-12-27 — Resumed after the package update. Applied the compatibility changes from upstream f69cc56 without merging, as required by the implement oracle.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T11:37:19Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T11:41:50Z
- Conflict: verify found origin/master (de84987f9) conflicting in .github/workflows/benchmark.yml, Directory.Packages.props, benchmarks/readme.md, tests/timewarp-jaribu/single-file-tests/core/test-runner.tautology.fixtures.cs, tools/dev-cli/endpoints/benchmark-measure.cs, tools/dev-cli/endpoints/benchmark-report.cs, tools/dev-cli/endpoints/working-set-sampler.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T11:37:23Z
- 2026-12-27 — Review oracle, round 1: claude-opus-5-6, axis general, effort 3, reviewed 639e4f17f. 0 findings.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session f1541279-c312-44f8-a15f-0ad035050469, max-turns 200, artifacts verdict.json — 2026-12-27T11:43:35Z

## Review

- Round 1: Done

## Notes

RR-benchmarks-10 concerns the deleted Markdown report. Removing its writer eliminates both the misleading commit header and the filename collision. The remaining command emits JSON to stdout.

The earlier audit failed verify-build after updating package pins. Upstream moved the CLI and test imports to shared usings and adapted WithFile and Download. The first resumed build exposed TW0007 in test sources too. Used upstream's import changes and qualified the types in the tautology fixture that master deleted. The verify fix pass retained the upstream deletion. No suppression was added.

## Results

Removed the cross-framework hosts, command, report writer, comparison-only packages and BenchmarkDotNet entry point. The in-process build passes the repository root explicitly and generates only the six Jaribu workloads and their shared probe. The probe keeps its per-test operations without writing host signals or allocation reports. Updated the CLI guidance and PR workflow to build the remaining in-process project.

### How to validate

#### Verify fix pass against de84987f9

- `dotnet run --file tools/dev-cli/dev.cs -- self-install` and `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.tautology.cs` passed the analyzer fixture test.
- Smoke with `./bin/dev benchmark list` and `./bin/dev --capabilities`. Expect six workloads and no framework-compare command. Passed.
- Smoke with `./bin/dev benchmark run startup --base HEAD --samples 3 --warmup 1`. Expect a dev-benchmark/v1 verdict. Received win against 7add7b9.
- Run `dotnet artifacts/benchmarks/startup/head/jaribu-in-process.dll --metric <name>` for each listed workload. Expect positive ns= values. All six passed.
- `ganda repo audit --fix` passed 50 checks with zero failures and one written-paths warning for two unmatched paths.

#### Earlier implementation pass

- `dotnet run --file tools/dev-cli/dev.cs -- self-install` passed.
- `./bin/dev build` passed after the test import fixes.
- Ran `./bin/dev test <files>` sequentially with paths under `tests/timewarp-jaribu/single-file-tests/`. The deterministic and static coverage partial classes failed standalone compilation because their parent defines ProbeTimeoutMilliseconds. Ran the parent separately. Those partials and the three fixture files have no standalone guard and CI compiles them with their suites.
- `core/release-gate.decisions.cs` passed.
- `core/slow-tests.report.cs` passed.
- `core/test-runner.durations.cs` passed.
- `core/test-runner.tautology.cs` passed.
- `core/test-runner.telemetry.cs` passed.
- `core/test-runner.timeout-policy.cs` passed.
- `mtp/mtp-review-cleanups.cs` passed.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs` passed all 17 tests, including both partials.
- Smoke with `./bin/dev benchmark list` and `./bin/dev --capabilities`. Expect six workloads and no framework-compare command. Passed.
- Smoke with `./bin/dev benchmark run startup --base HEAD --samples 3 --warmup 1`. Expect a dev-benchmark/v1 verdict. Passed with noise against 4186ee5.
- Run `dotnet artifacts/benchmarks/startup/head/jaribu-in-process.dll --metric <name>` for startup, volume-1k, volume-10k, parameterized, async-1k and fixtures. Expect positive ns= values. All six passed. Missing and unknown inputs exited 1 as expected.
- `ganda repo audit --fix` passed 50 checks with zero failures. The written-paths advisory lists the existing `_Imports.cs` and `*.g.cs` patterns in .editorconfig.

### Review disposition

- Rounds: 1. Effort 3, roster general.
- Findings: 0 bug, 0 suggestion, 0 nit. Open 0, fixed 0, wontfix 0.
- Disposition: clean.
- The restated goal matches the task. No misread.
- Files: `review/review-framework.md`, `review/round-1/`.
