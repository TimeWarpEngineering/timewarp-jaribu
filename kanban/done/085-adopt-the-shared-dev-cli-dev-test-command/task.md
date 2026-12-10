# Adopt the shared DevCli dev test command

## Description

timewarp-nuru task 614 ships a shared `test` command in `TimeWarp.Nuru.DevCli`:
`dev test` runs the full suite, `dev test <file1> <file2> ...` runs only those files, each alone
and in order, with a PASS/FAIL line per file and exit 1 when any fails. It takes Jaribu's
`--filter`, `--filter-tag`, `--exclude-tag`, `--filter-class` and `--filter-method`, and a runner
that cannot honour an option refuses the run instead of ignoring it.

This repo's `tools/dev-cli/endpoints/test-command.cs` is a bare `test` that always runs the
whole CI suite, so the ganda implement brief's `./bin/dev test <files>` fails here (the task 083
walk looped `dotnet run --file` over six runfiles by hand, 196s). Adopt the shared command.

The command is opt-in. The package docs are `source/timewarp-nuru-devcli/dev-test.md` in
timewarp-nuru (shipped in the package readme's `dev test` section).

## Requirements

1. Bump `TimeWarp.Nuru.DevCli` and `TimeWarp.Nuru` in `Directory.Packages.props` from
   4.0.0-beta.21 to 4.0.0-beta.22. That release carries timewarp-nuru task 614.
2. Delete this repo's own `TestCommand` and compile
   `$(NuruDevCliContentDirectory)test/*.cs` in `tools/dev-cli`.
3. Register the runner in `DevTestRunners.ConfigureRunner`. Named files are Jaribu runfiles, so
   `JaribuDevTestRunner` (`$(NuruDevCliContentDirectory)test-runners/jaribu-dev-test-runner.cs`)
   fits for files. The full suite here also runs the CI-safe MTP project, so either implement
   `IDevTestRunner` (suite: today's CiTestSuite steps; file: `dotnet run --file`), or wrap the
   Jaribu runner and override only `RunSuiteAsync`.
4. Declare only the selection options the runner passes through. Under MTP (`dotnet test`) this
   repo could honour all five for the suite; the runfile path honours only the tag options. A
   refused option must name itself and exit non-zero.
5. `dev test` with no arguments still runs exactly what CI runs today.
6. Set `<Version>` in `source/Directory.Build.props` from 1.0.0-beta.21 to 1.0.0-beta.22 in this
   pull request. The last GitHub release is `v1.0.0-beta.21`. The prerelease suffix is `-beta.N`,
   never `+beta.N`. This task does not cut the release.

## Goal (implementer restatement)

Replace this repo's own `dev test` with the shared `TimeWarp.Nuru.DevCli` 4.0.0-beta.22 command so
`./bin/dev test <file1> <file2>` runs each named Jaribu runfile alone, in order, with a PASS/FAIL
line each and exit 1 when any fails, while bare `./bin/dev test` still runs exactly the CI suite
(the CI runner runfile, then the CI-safe MTP project with coverage).

Acceptance:
- `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` pinned at 4.0.0-beta.22.
- `tools/dev-cli/endpoints/test-command.cs` deleted; `$(NuruDevCliContentDirectory)test/*.cs` and
  the Jaribu runner content compiled.
- A repo runner registered in `DevTestRunners.ConfigureRunner`: suite = `CiTestSuite`, file =
  `dotnet run --file` (the shared `JaribuDevTestRunner`).
- The runner declares only `--filter-tag` / `--exclude-tag` (passed as `JARIBU_FILTER_TAG` /
  `JARIBU_EXCLUDE_TAG`, read by both suite legs and by runfiles). `--filter`, `--filter-class`,
  `--filter-method` refuse the run with a message naming the option and exit non-zero.
- `<Version>` in `source/Directory.Build.props` is 1.0.0-beta.22.

## Checklist

- [x] `TimeWarp.Nuru.DevCli` and `TimeWarp.Nuru` pinned at 4.0.0-beta.22; `ganda nuget outdated` reports nothing outdated
- [x] Own `test-command.cs` removed; shared content compiled
- [x] Runner registered; full suite unchanged
- [x] `./bin/dev test <file1> <file2>` runs each file alone and fails on a failing file
- [x] Unsupported selection options refuse the run
- [x] `<Version>` in `source/Directory.Build.props` is 1.0.0-beta.22

## Results

`dev test` now comes from TimeWarp.Nuru.DevCli 4.0.0-beta.22 (TimeWarp.Nuru and TimeWarp.Nuru.DevCli bumped from beta.21). The repo's own `tools/dev-cli/endpoints/test-command.cs` is deleted, and a new `tools/dev-cli/Directory.Build.targets` compiles the shared `test/*.cs` plus `test-runners/jaribu-dev-test-runner.cs`. It sits in a targets file because package props set `NuruDevCliContentDirectory` after `Directory.Build.props`, and the runfile's pre-restore evaluation saw an empty property. `tools/dev-cli/endpoints/ci-dev-test-runner.cs` registers `CiDevTestRunner` in `DevTestRunners.ConfigureRunner`. Its full suite is `CiTestSuite`, the same call `dev workflow` makes in CI (the ci-runner runfile, then the CI-safe MTP project with coverage). A named file goes to the shared `JaribuDevTestRunner` (`dotnet run --file` from the repo root). The runner declares only `--filter-tag` / `--exclude-tag`. `CiTestSuite.RunAsync` gained an environment overload, so a bare `dev test --filter-tag x` passes `JARIBU_FILTER_TAG` to both legs. `dev workflow` still calls the old overload with no extra environment. `--filter`, `--filter-class` and `--filter-method` are refused by name with exit 1. `<Version>` is 1.0.0-beta.22. `agent.md` documents the file form. `ganda nuget outdated`: all packages up to date.

### How to validate

Gates (recorded once):
- `./bin/dev build`: passed.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` (tools/dev-cli changed): passed. The first attempt failed on `$(NuruDevCliContentDirectory)` being empty in Directory.Build.props, then on TWA0023 and RS0030 (Console). All three are fixed with no suppressions.
- Test files: no test file was added or edited, and no test file covers `CiTestSuite` or the dev CLI test route. The smoke runs below exercise the change. The full suite was not run locally; CI runs `dev workflow`, which calls the unchanged `CiTestSuite.RunAsync(repoRoot, ct)`.
- `./bin/dev deps check`: not a command in this dev CLI.

Smoke:
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/release-gate.decisions.cs <temp failing runfile> tests/timewarp-jaribu/single-file-tests/core/test-runner.edges.cs`. Expect a PASS/FAIL line per file in order, `2 passed, 1 failed`, and exit 1. Observed exactly that; the temp file was deleted afterwards.
- `./bin/dev test --filter-class Foo`. Expect `the jaribu-ci runner does not support --filter-class. Nothing ran.` and exit 1. Observed. `--filter x --filter-method y` names both options.
- `./bin/dev test nope.cs`. Expect `test file not found: nope.cs` and exit 1. Observed.
- `./bin/dev test --filter-tag Jaribu --exclude-tag Slow tests/timewarp-jaribu/single-file-tests/core/test-runner.edges.cs`. Expect `(filtered by tag: Jaribu)`, PASS and exit 0. Observed.
- `./bin/dev test` (no args). Expect the CI suite: the ci-runner runfile, then the MTP project. CI covers this.

### Review

Round 1, roster general, effort 2. Counts: bug 0, suggestion 0, nit 0 (all statuses 0). Disposition: clean. No wontfix and no escalation. The restatement matches the task, so there is no misread under Learnings. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Created: 1558771 (2026-12-08), filed from timewarp-nuru task 614
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 8b99e2b4-aaa2-4d7c-b914-dade465ecb37, max-turns 500, Done — 2026-12-10T03:14:39Z
- Review oracle: general (grok, session 01a25df2-2c38-7fd0-b438-80d0cd7532d9, ganda session 3114859), effort 2, round 1, clean — 2026-12-10
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25df2-2c38-7fd0-b438-80d0cd7532d9, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-10T03:20:13Z

## Review

- Round 1: Done

## Notes

- 2026-12-10: TimeWarp.Nuru.DevCli 4.0.0-beta.22 is on nuget.org and its release notes list task 614, so the release prerequisite is met. Steven asked for the Jaribu version bump in this same task.
- Source: timewarp-nuru task 614 (shared DevCli `dev test`), walk retro of this repo's task 083
  (https://github.com/TimeWarpEngineering/timewarp-jaribu/pull/78).
