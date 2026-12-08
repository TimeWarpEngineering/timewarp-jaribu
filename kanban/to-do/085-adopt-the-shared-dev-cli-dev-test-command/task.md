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

## Depends on

A `TimeWarp.Nuru.DevCli` release that contains timewarp-nuru task 614 (4.0.0-beta.22 or later).
This repo pins 4.0.0-beta.20.

## Requirements

1. Bump `TimeWarp.Nuru.DevCli` to the release that carries task 614.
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

## Checklist

- [ ] DevCli bumped to the release with nuru 614
- [ ] Own `test-command.cs` removed; shared content compiled
- [ ] Runner registered; full suite unchanged
- [ ] `./bin/dev test <file1> <file2>` runs each file alone and fails on a failing file
- [ ] Unsupported selection options refuse the run

## Session

- Created: 1558771 (2026-12-08), filed from timewarp-nuru task 614

## Notes

- Source: timewarp-nuru task 614 (shared DevCli `dev test`), walk retro of this repo's task 083
  (https://github.com/TimeWarpEngineering/timewarp-jaribu/pull/78).
