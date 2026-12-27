## Goal (implementer restatement)

- Delete the comparison with other test frameworks.
- RR-benchmarks-06 — Delete `dev framework-compare`, `endpoints/benchmark-*.cs`, `working-set-sampler.cs`, the Fixie, TUnit, xUnit and Jaribu MTP hosts, their emitters and the packages only they use.
- RR-benchmarks-02 — Remove `benchmark-in-process.cs`, `InProcessFilters`, `AppendInProcess`, the `BenchmarkSwitcher` half of `in-process/program.cs`, the attributes on `JaribuRunnerBench`, and the package.
- Keep `dev benchmark run` and the same six workloads.
- RR-benchmarks-10 — Add "uncommitted changes" to the header and the time to the file name. Delete or correct the rest.
- Delete the generator's own search for the repository root (`generate-workloads.cs:92-112`).
- This makes RR-benchmarks-04, RR-benchmarks-07, and RR-benchmarks-08 moot.
- Check that each place still looks as described before changing it. Change only what this card names. Stop before a release.

## Session

- 2026-12-27 — Implementer in the task 127 claim. Checked the current endpoints, generator, project and package references against the findings from task 094.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-27T09:24:00Z

## Notes

RR-benchmarks-10 concerns the deleted Markdown report. Removing its writer eliminates both the misleading commit header and the filename collision. The remaining command emits JSON to stdout.

## Results

Removed the cross-framework hosts, command, report writer, comparison-only packages and BenchmarkDotNet entry point. The in-process build passes the repository root explicitly and generates only the six Jaribu workloads and their shared probe. The probe keeps its per-test operations without writing host signals or allocation reports. Updated the CLI guidance and benchmark build workflow.

### How to validate

- `./bin/dev build` passed after `dotnet run --file tools/dev-cli/dev.cs -- self-install` rebuilt the CLI.
- No test files changed. Searching tests for the changed types found no covering runfiles.
- Smoke with `./bin/dev benchmark list` and `./bin/dev --capabilities`. Expect six names and no framework comparison route. Both checks passed.
- Smoke with `./bin/dev benchmark run startup --base HEAD --samples 3 --warmup 1`. Expect a dev-benchmark/v1 JSON verdict. Passed with noise against 0898aa0b.
- Run `dotnet artifacts/benchmarks/startup/head/jaribu-in-process.dll --metric <name>` for startup, volume-1k, volume-10k, parameterized, async-1k and fixtures. Expect one positive ns= value each. All six passed. Missing arguments and an unknown name both exited 1 as expected.
- `ganda repo audit --fix` failed verify-build after package-pin-currency updated the TimeWarp packages. The build and smoke results above precede those upgrades. The audit reported 49 passes, one failure and two warnings.
- The upgraded TimeWarp.Nuru.DevCli 4.0.0-beta.31 shared jaribu-dev-test-runner.cs:77 and ci-test-suite.cs:76 call DotNetRunBuilder.WithFile, unavailable with Amuru.Tools 3.0.0-beta.19 (CS1061). Release-promotion.cs:116 passes a string where Download expects a long (CS1503). TW0007 also rejects file-level imports in release-gate.cs, slow-tests-report.cs and slow-tests-signoz.cs. Resume after the shared package compatibility and CLI migration are resolved, then repeat validation with the updated pins.

## Blocked

2026-12-27: Resolve the audit-required Nuru.DevCli and Amuru.Tools incompatibility involving DotNetRunBuilder.WithFile, migrate the release command to the updated Download signature, and resolve TW0007 diagnostics in the CLI runfiles. Then rerun validation and push.
