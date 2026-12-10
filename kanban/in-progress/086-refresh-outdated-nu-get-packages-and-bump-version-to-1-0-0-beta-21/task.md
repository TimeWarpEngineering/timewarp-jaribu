# Refresh outdated NuGet packages and bump version to 1.0.0-beta.21

## Goal (implementer restatement)

Ship one prerelease that carries every package `ganda nuget outdated` still reports, and move
Jaribu's package version from 1.0.0-beta.20 to 1.0.0-beta.21. The pins live only in
`Directory.Packages.props`. The five packages named in the brief stay at those `To` versions
unless the live outdated list is newer, in which case the newer version is the pin. The
version element in `source/Directory.Build.props` uses the `-beta.21` suffix. This task does
not publish the package. The library still builds, the tests that exercise the types that call
TimeWarp.Amuru still pass, and the TUnit and xUnit benchmark projects still build. A fresh
`ganda nuget outdated` run lists nothing.

## Description

Take every package `ganda nuget outdated` reported on 2026-12-10 and set the next prerelease
version, so one release carries them. Edit `Directory.Packages.props` in this repo only.

| Package | From | To | Use |
|---------|------|----|-----|
| TimeWarp.Amuru | 3.0.0-beta.13 | 3.0.0-beta.14 | library: `source/timewarp-jaribu/timewarp-jaribu.csproj` |
| TimeWarp.Amuru.Tools | 3.0.0-beta.13 | 3.0.0-beta.14 | library: `source/timewarp-jaribu/timewarp-jaribu.csproj` |
| Microsoft.CodeAnalysis.NetAnalyzers | 11.0.100 | 11.0.101 | dev-only: `Directory.Build.props` |
| TUnit | 1.87.12 | 1.90.6 | dev-only: `benchmarks/tunit/tunit-bench.csproj` |
| xunit.v3.mtp-v2 | 4.0.3 | 4.0.4 | dev-only: `benchmarks/xunit/xunit-bench.csproj` |

Version: set `<Version>` in `source/Directory.Build.props` from 1.0.0-beta.20 to 1.0.0-beta.21
in this pull request. The last GitHub release is `v1.0.0-beta.20`. The prerelease suffix is
`-beta.N`, never `+beta.N`. This task does not cut the release.

If `ganda nuget outdated` lists a newer version of one of these, or another package, when the
work starts, take that too and list it in `## Results`.

## Checklist

- [x] `Directory.Packages.props` pins the five packages at the `To` versions above
- [x] `<Version>` in `source/Directory.Build.props` is 1.0.0-beta.21
- [x] `./bin/dev build` is clean, and the tests that cover the types calling TimeWarp.Amuru pass
- [x] The TUnit and xunit benchmark projects still build
- [x] `ganda nuget outdated` reports nothing outdated
- [ ] `ganda repo audit` passes, including `package-pin-currency` (host audit step after this pass)

## Results

This pull request moves TimeWarp.Jaribu to 1.0.0-beta.21 so one prerelease carries the packages `ganda nuget outdated` reported on 2026-12-10. `Directory.Packages.props` now pins TimeWarp.Amuru and TimeWarp.Amuru.Tools at 3.0.0-beta.14, Microsoft.CodeAnalysis.NetAnalyzers at 11.0.101, TUnit at 1.90.6, and xunit.v3.mtp-v2 at 4.0.4. A fresh outdated check at the start of the work listed those same five versions and no other package, so no extra pin was taken. The release is not cut here.

### How to validate

Smoke: build the solution, run the two standalone runfiles that cover the types that call TimeWarp.Amuru (`RunfileCoverage` in `runfile-coverage.cs` / `runfile-coverage.static.cs`, and `JaribuTelemetry.ApplyTraceContext` in `jaribu-telemetry.export.cs`), generate benchmark workloads, and build the TUnit and xUnit benchmark projects at the startup workload. `./bin/dev test` does not accept file arguments, so each runfile is `dotnet run --file`, one after another. `./bin/dev deps check` is not a command in this CLI.

Expect: the solution build succeeds, both runfiles pass, both benchmark projects build with 0 warnings, and `ganda nuget outdated` reports every package up to date.

- `./bin/dev build` — pass
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs` — pass, 16/16. Standalone runfile (`#if !JARIBU_MULTI`).
- `dotnet run --file tests/timewarp-jaribu/single-file-tests/core/test-runner.telemetry.cs` — pass, 7/7. Standalone runfile (`#if !JARIBU_MULTI`). The inner probe failure is the case the parent asserts.
- `./bin/dev deps check` — not a command on this CLI (`Unknown command`). Gate does not apply.
- `dotnet build benchmarks/tunit/tunit-bench.csproj -c Release -p:BenchWorkload=startup --nologo` — pass, 0 warnings (after `dotnet run --file benchmarks/generator/generate-workloads.cs`)
- `dotnet build benchmarks/xunit/xunit-bench.csproj -c Release -p:BenchWorkload=startup --nologo` — pass, 0 warnings
- `ganda nuget outdated` — all 27 packages up to date

### Review disposition

- Rounds: 1. Effort 1, roster: general.
- Final counts: bug 0, suggestion 0, nit 1 (0 open, 0 fixed, 1 wontfix).
- Disposition: **accepted-exceptions**. M1 (nit): the benchmark build was checked at the `startup` workload only. It is accepted because the benchmarks are dev-only, the attributes involved are stable, and the bumps are minor/patch.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Created: a46fc965-ddd2-4a3d-85b1-a6bdc71a1516 (2026-12-10), filed for Steven after `ganda nuget outdated`
- Implementation: implementer walk (2026-12-10)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25d45-927e-7930-b4d3-bf5caab81d52, max-turns 500, Done — 2026-12-10T00:13:28Z
- Review oracle: claude (Anthropic, model claude-opus-5-5), effort 1, roster general, turn cap 80, round 1, disposition accepted-exceptions — 2026-12-10
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 676c5183-72f0-4a44-bae3-e45d56dbe010, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-10T00:14:36Z

## Review

- Round 1: Done
