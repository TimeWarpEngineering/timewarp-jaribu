# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 36992dfaf7230456d9ee03ad5851dcb022a5a979..4fc60f1a9e1e2da911bd725a12c0f87f35f3b166
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: Directory.Packages.props:39

Violation. The TUnit 1.92.1 -> 1.95.10 bump has no recorded validation, and no gate covers it. Trigger (produced): the only consumer is benchmarks/tunit/tunit-bench.csproj, which is not in timewarp-jaribu.slnx. benchmarks/readme.md says pull-request dev build and dev test do not compile the benchmark projects, and benchmark.yml runs only the Jaribu startup comparison. work.md records only ./bin/dev build, XML checks, manifest checks and the audit. TUnit 1.95.10 is absent from ~/.nuget/packages, where 1.92.1 is present, and benchmarks/tunit/obj does not exist in this worktree. Impact: if the new TUnit fails to restore or compile against the generated tests, this merges unnoticed and dev framework-compare fails on the tunit host. No actual break is shown; the bump is untested. Fix: run ./bin/dev framework-compare --runs 1 --workloads startup --hosts tunit --skip-in-process (the command task 087 recorded), or generate the workloads with dotnet run --file benchmarks/generator/generate-workloads.cs and build benchmarks/tunit/tunit-bench.csproj -c Release -p:BenchWorkload=startup (as task 086 did). Record the command and result under ## Results and ### How to validate in work.md, and fix any break it shows. Recurrence: a CI step that builds the benchmark hosts when Directory.Packages.props changes would catch this; that check does not exist today and is not required for this fix.

## Reviewer summary

Round 1 review of task 093 at 4fc60f1: one open finding, M1, so the walk needs a fix pass.

The product diff is correct against the task. All ten pins in Directory.Packages.props match the requested versions, both Roslyn pins stay at 5.12.0, and <Version> moves from 1.0.0-beta.26 to 1.0.0-beta.27. No tracked file outside kanban still carries a replaced version as a pin. The implementer's restatement matches the task, so there is no misread to record.

M1: the TUnit 1.92.1 -> 1.95.10 bump has no validation. Its only consumer, benchmarks/tunit/tunit-bench.csproj, is outside the solution, so dev build, dev test and pull-request CI never compile it, and the recorded gates do not mention it. TUnit 1.95.10 is not in this machine's NuGet cache. Tasks 086 and 087 both recorded a TUnit host build for their bumps. I have no evidence that the new version breaks the build; it is untested.

I read the diff, the recorded results, package manifests, CI workflows and earlier task records. I did not run a build, tests or the audit. The record says no tests were run locally, so the Amuru and OpenTelemetry runtime bumps rely on the full suite in the ubuntu CI leg. I wrote no kitchen files; the review disposition in ## Results is still to be added once M1 is closed.

## Reviewer detail

fix pass needed for open findings M1
