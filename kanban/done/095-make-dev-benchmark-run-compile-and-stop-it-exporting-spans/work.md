## Session

- Implementation by Codex on 2026-12-27 in the task 095 claim.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T00:23:57Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 2b63680c-a50b-4df3-b301-21b80d439bbb, max-turns 80, artifacts verdict.json — 2026-12-27T00:25:46Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T00:28:41Z

## Goal (implementer restatement)

- Make `dev benchmark run` compile, and stop it exporting spans.
- RR-benchmarks-01. Rename the lambda parameter `bench` to `jaribuRunnerBench` in `benchmarks/jaribu/in-process/metric-sample.cs`.
- RR-benchmarks-03. Stop `startup` and `fixtures` mostly measuring file writes and span export.
- At the start of `benchmarks/jaribu/in-process/program.cs`, clear `OTEL_EXPORTER_OTLP_ENDPOINT`.
- Set `JARIBU_DURATIONS=0` in the same place until task 129 makes the durations file opt-in via `JARIBU_DURATIONS_PATH`.
- Clear the endpoint for launched hosts in `benchmark-measure.cs` as well.
- Verify `dev benchmark run` completes for all six names. A `--base` commit from 286b71bc8 up to this fix still fails because the base side is built from its own files.
- Check each place against the review snapshot, change only what this card names and stop before a release.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

The six lambdas still used `bench`. The runner still honored `JARIBU_DURATIONS=0` and skipped export for an empty or missing endpoint. Neither benchmark entry point cleared the endpoint. The CLI itself retains its command telemetry.

## Results

All six named Jaribu benchmarks compile and run after renaming the workload lambda parameters to match the analyzer rule. The in-process host disables duration writes and clears the inherited OTLP endpoint before warmup or measurement. Framework comparison hosts also receive an empty endpoint. The Jaribu MTP startup comparison exited 0 with no connections from either test host launch.

No product change: Round 1 M1 requested evidence for the launched host. The smoke check confirmed the existing fix.

### Review disposition

- Disposition: `clean` after 2 rounds, effort 1, roster `general`.
- Final counts: 0 open, 1 fixed (M1, suggestion), 0 wontfix.
- M1 asked for a recorded run of the launched-host change. The `framework-compare` run under **Round 1 M1** below supplies it.
- Files: `review/review-framework.md`, `review/round-1/`, `review/round-2/`.

### How to validate

- `dotnet run --file tools/dev-cli/dev.cs -- self-install` passed.
- `./bin/dev build` passed.
- No test files reference `MetricSample`, `JaribuRunnerBench` or `BenchmarkMeasure`. The smoke runs below exercise the benchmark project directly.
- Smoke — run `./bin/dev benchmark run <name> --base HEAD --samples 3 --warmup 1` for each name on the fixed commit. Validation used an equivalent temporary snapshot of the fixed source (4a12e1ade) for the base.
- Expect — exit 0 and a `dev-benchmark/v1` verdict in ns. All six passed with verdict `noise` (startup, fixtures, async-1k, parameterized, volume-1k, volume-10k). None wrote to the supplied `JARIBU_DURATIONS_PATH`.
- Smoke — run `dotnet artifacts/benchmarks/startup/head/jaribu-in-process.dll --metric <name>` with a listening loopback HTTP endpoint in `OTEL_EXPORTER_OTLP_ENDPOINT`, `JARIBU_DURATIONS=1` and a fresh durations path.
- Expect — both startup and fixtures printed `ns=`, made zero connections to the listener and created no durations file.
- `ganda repo audit --fix` passed with 50 checks, zero failures and one advisory for three unmatched existing .editorconfig patterns (lines 11, 14 and 19).

#### Round 1 M1

- Smoke — start an HTTP listener on loopback and run `OTEL_EXPORTER_OTLP_ENDPOINT=http://127.0.0.1:33343 ./bin/dev framework-compare --runs 1 --workloads startup --hosts jaribu-mtp --skip-in-process` with the listener on that port.
- Expect — exit 0, one cold and one warm startup measurement in `benchmarks/results/latest.md`, and no connections from the measured host. Both launches passed on `79f5de43c071`.
- Matched each client port in `/proc/net/tcp` and `/proc/net/tcp6` to its socket inode and process file descriptor. All four connections came from the report's `dotnet --version` query (PID 938376) and `./bin/dev` (PID 937122). Each sent one trace request and one metrics request. The payload service names were `dotnet-cli` and `timewarp-jaribu-dev`, respectively.
- The fix pass `./bin/dev build` passed. `ganda repo audit --fix` passed with 50 checks, zero failures and one warning for three unmatched paths. M1 named no test file and this pass changed none.
