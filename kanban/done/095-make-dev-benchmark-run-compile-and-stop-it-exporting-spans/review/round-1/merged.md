# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: ca109ab51f199af4814e0cd16a29957cc486d0e0..b083c665094d8697d5b3af9558e7bf19a7318929
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tools/dev-cli/endpoints/benchmark-measure.cs:281

Opportunity. The recorded validation does not run the launched-host change. Trigger (produced): BenchmarkMeasure.RunAsync is reached only through BenchmarkSuite, which only `dev framework-compare` calls (benchmark-suite.cs:57-65, framework-compare-command.cs:55). Every smoke run in work.md uses `dev benchmark run` or the in-process dll, and neither calls this helper. No benchmarks/results folder exists in the worktree, and pull-request CI does not run framework-compare. self-install and dev build only show that the line compiles. Impact: Results states that framework comparison hosts receive an empty endpoint, but no recorded run shows a host still builds and launches with it. No break is shown; from reading the code, a blank endpoint is skipped by jaribu-telemetry.export.cs, so the change looks correct. Fix: run `./bin/dev framework-compare --runs 1 --workloads startup --hosts jaribu-mtp --skip-in-process` with OTEL_EXPORTER_OTLP_ENDPOINT set to a listening loopback endpoint, and record the command, the exit code and whether the test host connected under ## Results and ### How to validate in work.md. The dev CLI exports its own command span by design, so tell that connection apart from one made by the test host. Fix any break it shows. Recurrence: a pull-request build of the benchmark projects is already proposed by the task 094 review (RR-benchmarks-05); no new check is needed here.

## Reviewer summary

Round 1 review of task 095 at b083c66: one open finding, M1, so the walk needs a fix pass. I found no defect in the code.

The code matches the card. The six lambdas in metric-sample.cs are renamed to `jaribuRunnerBench`. program.cs clears `OTEL_EXPORTER_OTLP_ENDPOINT` and sets `JARIBU_DURATIONS=0` before anything runs. benchmark-measure.cs passes an empty endpoint to the hosts it launches. The runner reads both variables only when a run starts, and treats a blank endpoint as "do not export", so both settings take effect in time. The implementer's restatement matches the task, so there is no misread to record.

M1: the benchmark-measure.cs change was compiled but never run. Only `dev framework-compare` uses that helper, and every recorded smoke run uses `dev benchmark run` or the in-process dll. One short framework-compare run, recorded in work.md, closes it.

The recorded evidence for `dev benchmark run` is good: all six names completed, and startup and fixtures made no export connections and wrote no durations file. The snapshot used as the base side has the same benchmarks/ and tools/ files as the reviewed commit.

Two changes are not on the card and are not mentioned in Results. The version moves to 1.0.0-beta.28, which is expected because beta.27 is already tagged. BannedSymbols.txt now names the `tw-amuru` skill, which looks like an audit --fix change. Neither is a finding.

In framework-compare, the launched Jaribu hosts still write the durations file. The card asks only for the endpoint there, and task 129 removes the file write at its source.

I read the diff, call sites, task records and the finished repository review. I ran no build, tests, audit or targeted check, and wrote no kitchen files. The review disposition in ## Results is still to be added once M1 is closed.

## Reviewer detail

fix pass needed for open findings M1
