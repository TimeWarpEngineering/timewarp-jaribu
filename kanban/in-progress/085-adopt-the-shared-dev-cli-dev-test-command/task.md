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

## Checklist

- [ ] `TimeWarp.Nuru.DevCli` and `TimeWarp.Nuru` pinned at 4.0.0-beta.22; `ganda nuget outdated` reports nothing outdated
- [ ] Own `test-command.cs` removed; shared content compiled
- [ ] Runner registered; full suite unchanged
- [ ] `./bin/dev test <file1> <file2>` runs each file alone and fails on a failing file
- [ ] Unsupported selection options refuse the run
- [ ] `<Version>` in `source/Directory.Build.props` is 1.0.0-beta.22

## Session

- Created: 1558771 (2026-12-08), filed from timewarp-nuru task 614

## Notes

- 2026-12-10: TimeWarp.Nuru.DevCli 4.0.0-beta.22 is on nuget.org and its release notes list task 614, so the release prerequisite is met. Steven asked for the Jaribu version bump in this same task.
- Source: timewarp-nuru task 614 (shared DevCli `dev test`), walk retro of this repo's task 083
  (https://github.com/TimeWarpEngineering/timewarp-jaribu/pull/78).
