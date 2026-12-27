# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: ca109ab51f199af4814e0cd16a29957cc486d0e0..b083c665094d8697d5b3af9558e7bf19a7318929
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tools/dev-cli/endpoints/benchmark-measure.cs:281

Opportunity. The recorded validation does not run the launched-host change. Trigger (produced): BenchmarkMeasure.RunAsync is reached only through BenchmarkSuite, which only `dev framework-compare` calls (benchmark-suite.cs:57-65, framework-compare-command.cs:55). Every smoke run in work.md uses `dev benchmark run` or the in-process dll, and neither calls this helper. No benchmarks/results folder exists in the worktree, and pull-request CI does not run framework-compare. self-install and dev build only show that the line compiles. Impact: Results states that framework comparison hosts receive an empty endpoint, but no recorded run shows a host still builds and launches with it. No break is shown; from reading the code, a blank endpoint is skipped by jaribu-telemetry.export.cs, so the change looks correct. Fix: run `./bin/dev framework-compare --runs 1 --workloads startup --hosts jaribu-mtp --skip-in-process` with OTEL_EXPORTER_OTLP_ENDPOINT set to a listening loopback endpoint, and record the command, the exit code and whether the test host connected under ## Results and ### How to validate in work.md. The dev CLI exports its own command span by design, so tell that connection apart from one made by the test host. Fix any break it shows. Recurrence: a pull-request build of the benchmark projects is already proposed by the task 094 review (RR-benchmarks-05); no new check is needed here.

## Reviewer notes

Reviewed the product diff (metric-sample.cs, program.cs, benchmark-measure.cs, BannedSymbols.txt, source/Directory.Build.props) against the task, the implementer restatement, the recorded Results and the original findings from task 094. The six lambda renames are complete, and no `bench` parameter is left in the hand-written benchmark sources. The two environment settings in program.cs run before the first runner call. JaribuTelemetry.EnsureStarted reads the endpoint on the first run and JaribuDurations reads its opt-out from the environment, so neither value is read too early. A blank endpoint is treated as unset, so the empty string passed to launched hosts disables export for Jaribu hosts. The durations file is still written by Jaribu hosts under framework-compare; the card limits the opt-out to program.cs and task 129 removes the write, so this is not a finding. The version bump follows the tagged beta.27, and the BannedSymbols text change is harmless. The restatement matches the task. The record covers `dev benchmark run` for all six names, and the snapshot it used matches the reviewed commit in benchmarks/ and tools/. The record does not cover the benchmark-measure.cs change, which only framework-compare reaches; that is M1. No build, test, audit or targeted check command was run in this review.
