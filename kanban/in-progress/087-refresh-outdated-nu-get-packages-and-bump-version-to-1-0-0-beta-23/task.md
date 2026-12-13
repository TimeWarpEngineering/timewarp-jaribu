# Refresh outdated NuGet packages and bump version to 1.0.0-beta.23

## Description

Take every package `ganda nuget outdated` reported on 2026-12-13 and set the next prerelease
version, so one release carries them. Edit `Directory.Packages.props` in this repo only.

| Package | From | To | Use |
|---------|------|----|-----|
| TimeWarp.Amuru | 3.0.0-beta.14 | 3.0.0-beta.15 | library: `source/timewarp-jaribu/timewarp-jaribu.csproj` |
| TimeWarp.Amuru.Tools | 3.0.0-beta.14 | 3.0.0-beta.15 | library: `source/timewarp-jaribu/timewarp-jaribu.csproj` |
| TimeWarp.Nuru | 4.0.0-beta.22 | 4.0.0-beta.23 | dev-only: `tools/dev-cli/Directory.Build.props` |
| TimeWarp.Nuru.DevCli | 4.0.0-beta.22 | 4.0.0-beta.23 | dev-only: `tools/dev-cli/Directory.Build.props` |
| TUnit | 1.90.6 | 1.92.1 | dev-only: `benchmarks/tunit/tunit-bench.csproj` |

Version: set `<Version>` in `source/Directory.Build.props` from 1.0.0-beta.22 to 1.0.0-beta.23
in this pull request. The last GitHub release is `v1.0.0-beta.22`. The prerelease suffix is
`-beta.N`, never `+beta.N`. This task does not cut the release.

If `ganda nuget outdated` lists a newer version of one of these, or another package, when the
work starts, take that too and list it in `## Results`.

## Goal (implementer restatement)

Bring every package `ganda nuget outdated` flags up to its newest version and set the library
version to the next prerelease, all in one pull request so the next release carries them.

Acceptance:
- `Directory.Packages.props` pins TimeWarp.Amuru and TimeWarp.Amuru.Tools at 3.0.0-beta.15,
  TimeWarp.Nuru and TimeWarp.Nuru.DevCli at 4.0.0-beta.23, and TUnit at 1.92.1.
- `source/Directory.Build.props` `<Version>` is 1.0.0-beta.23 (`-beta.N` suffix).
- `./bin/dev build` is clean; the runfile-coverage tests (the Amuru call sites) pass.
- The dev CLI rebuilds on DevCli 4.0.0-beta.23 and `dev test <file>` and `dev benchmark list` run.
- The TUnit benchmark project builds.
- `ganda nuget outdated` reports nothing outdated. The host audit covers `package-pin-currency`.

## Checklist

- [x] `Directory.Packages.props` pins the five packages at the `To` versions above
- [x] `<Version>` in `source/Directory.Build.props` is 1.0.0-beta.23
- [x] `./bin/dev build` is clean, and the tests that cover the types calling TimeWarp.Amuru pass
- [x] The dev CLI still builds on the new DevCli: `./bin/dev test <file>` and `./bin/dev benchmark list` run
- [x] The TUnit benchmark project still builds
- [x] `ganda nuget outdated` reports nothing outdated
- [ ] `ganda repo audit` passes, including `package-pin-currency`

## Session

- Created: a46fc965-ddd2-4a3d-85b1-a6bdc71a1516 (2026-12-13), filed for Steven after `ganda nuget outdated`
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 63d468ca-fc7c-477f-85c3-6d47f7875f85, max-turns 500, Done — 2026-12-13T09:49:17Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7), effort 1, roster general, turn cap 80, round 1, disposition clean — 2026-12-13
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26ece-8e74-7da0-a8ea-5e1dd68c6d3a, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-13T09:53:32Z

## Results

Refreshes the five packages `ganda nuget outdated` flagged on 2026-12-13 and bumps the library
version to 1.0.0-beta.23. TimeWarp.Amuru and TimeWarp.Amuru.Tools move 3.0.0-beta.14 → 3.0.0-beta.15,
TimeWarp.Nuru and TimeWarp.Nuru.DevCli move 4.0.0-beta.22 → 4.0.0-beta.23 (dev CLI only), and
TUnit moves 1.90.6 → 1.92.1 (TUnit benchmark host only). `<Version>` in `source/Directory.Build.props`
is now 1.0.0-beta.23. No code change was needed; no other package was outdated when the work started,
and `ganda nuget outdated` now reports all packages up to date. This PR does not cut the release.

Gates (tree of this commit):
- `./bin/dev build`: Build completed successfully (no warnings or errors).
- `dotnet run --file tools/dev-cli/dev.cs -- self-install`: dev CLI rebuilt on TimeWarp.Nuru.DevCli 4.0.0-beta.23.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs`: 16/16 passed (covers the Amuru `Shell.Builder` / `DotNet.Builder` call sites in `runfile-coverage*.cs`).
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.static.cs` and the other `runfile-coverage.*.cs` files have no `#if !JARIBU_MULTI` guard (not standalone runfiles); CI runs them.
- `./bin/dev benchmark list`: lists the six benchmarks.
- `./bin/dev framework-compare --runs 1 --workloads startup --hosts tunit --skip-in-process`: TUnit host built and ran; report header shows TUnit 1.92.1.
- `ganda nuget outdated`: All packages are up to date.
- `./bin/dev deps check`: not run; the dev CLI has no `deps` command.
- `ganda repo audit` (incl. `package-pin-currency`): left to the host audit step.

### How to validate

Smoke:
- `./bin/dev build`
- `ganda nuget outdated`
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs`
- `./bin/dev benchmark list`

Expect: the build succeeds, `ganda nuget outdated` prints "All packages are up to date!", the
runfile-coverage tests pass 16/16, and the benchmark list prints six entries.

### Review disposition

- Rounds: 1. Effort 1, roster: general.
- Final counts: bug 0, suggestion 0, nit 0 (0 open, 0 fixed, 0 wontfix).
- Disposition: **clean**. No findings. The implementer restatement matches the task; no misread under Learnings.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done
