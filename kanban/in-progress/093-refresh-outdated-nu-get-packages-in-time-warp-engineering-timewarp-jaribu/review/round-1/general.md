# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 36992dfaf7230456d9ee03ad5851dcb022a5a979..4fc60f1a9e1e2da911bd725a12c0f87f35f3b166
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: Directory.Packages.props:39

Violation. The TUnit 1.92.1 -> 1.95.10 bump has no recorded validation, and no gate covers it. Trigger (produced): the only consumer is benchmarks/tunit/tunit-bench.csproj, which is not in timewarp-jaribu.slnx. benchmarks/readme.md says pull-request dev build and dev test do not compile the benchmark projects, and benchmark.yml runs only the Jaribu startup comparison. work.md records only ./bin/dev build, XML checks, manifest checks and the audit. TUnit 1.95.10 is absent from ~/.nuget/packages, where 1.92.1 is present, and benchmarks/tunit/obj does not exist in this worktree. Impact: if the new TUnit fails to restore or compile against the generated tests, this merges unnoticed and dev framework-compare fails on the tunit host. No actual break is shown; the bump is untested. Fix: run ./bin/dev framework-compare --runs 1 --workloads startup --hosts tunit --skip-in-process (the command task 087 recorded), or generate the workloads with dotnet run --file benchmarks/generator/generate-workloads.cs and build benchmarks/tunit/tunit-bench.csproj -c Release -p:BenchWorkload=startup (as task 086 did). Record the command and result under ## Results and ### How to validate in work.md, and fix any break it shows. Recurrence: a CI step that builds the benchmark hosts when Directory.Packages.props changes would catch this; that check does not exist today and is not required for this fix.

## Reviewer notes

Reviewed the product diff (Directory.Packages.props and source/Directory.Build.props) against the original task and the implementer restatement, plus the recorded Results. All ten pins match the requested versions, the Roslyn ceilings are unchanged at 5.12.0, and the package version is 1.0.0-beta.27 with the correct suffix form. The restatement matches the task. Package manifests show no conflict: Nuru 4.0.0-beta.28 asks for Amuru 3.0.0-beta.17 and OpenTelemetry 1.21.0 as minimums, both met by the new pins, and the OTLP exporter 1.22.0 depends on OpenTelemetry 1.22.0. A search of tracked files outside kanban found no leftover pin on a replaced version; the remaining 1.21.0 mention is a comment about advisories that is still true. The recorded build covers the solution projects and analyzers. Pull-request CI compiles the dev CLI and runs the full test suite on ubuntu, which covers the Nuru, DevCli, Amuru and OpenTelemetry bumps. The TUnit bump is covered by neither the record nor CI, which is M1. No build, test, audit or targeted check command was run in this review.
