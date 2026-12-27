# Jaribu test plan

This suite checks `TestRunner`, the sinks, and the pieces of the Microsoft.Testing.Platform adapter that can be asserted from a runfile. Jaribu runs the suite against itself. Each meta-test class is the only `[ModuleInitializer]` registration in its file. Intentional failures live in nested fixtures that the meta-test drives through `RunTestsAsync`, so a green run exits 0.

## Layout

| Path | What it holds |
|------|----------------|
| `tests/timewarp-jaribu/single-file-tests/core/` | Discovery, tags, filter parity, skip, `[Input]`, edges, hooks, session fixtures, cancellation, timeouts, runner guards, and runfile coverage relaunch, including a deterministic `/_/` path map |
| `tests/timewarp-jaribu/single-file-tests/api/` | Structured `TestRunStats` and multi-class registration |
| `tests/timewarp-jaribu/single-file-tests/output/` | `TerminalSink` tables and reporting |
| `tests/timewarp-jaribu/single-file-tests/mtp/` | MTP node identity and the packed-props transitive consumer |
| `tests/timewarp-jaribu/multi-file-runners/` | `ci-runner/` and `mtp-runner/` |
| `tests/timewarp-jaribu/coverage-tool-fake/` | Stand-in for `dotnet-coverage` used by the runfile coverage tests |
| `tests/timewarp-jaribu/coverage-muxer-host/` | `dotnet app.dll` host that proves the relaunch keeps the entry assembly |
| `tests/timewarp-jaribu-mtp-validation/` | Samples with intentional failures for an out-of-process adapter check. `./bin/dev test` does not run this project |

`tests/timewarp-jaribu/multi-file-runners/ci-safe-tests.props` is the compile set shared by the CI runner and the MTP runner. Only `ci-runner/Directory.Build.props` adds the six child-process suites.

Files are kebab-case `sut.action.cs`. A large behavior is split across a meta-test file and sibling fixtures that the meta-test includes. There is no `tests/TimeWarp.Jaribu.Tests/` tree.

## How to run

```bash
./bin/dev test
dotnet test tests/timewarp-jaribu/multi-file-runners/mtp-runner/
```

`./bin/dev test` runs `tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs`. A single file also runs on its own:

```bash
dotnet run tests/timewarp-jaribu/single-file-tests/core/test-runner.discovery.cs
```

Runfiles use `#!/usr/bin/env -S dotnet --`.

## What a green run means

- Verify that discovery runs only public static non-generic `Task` tests declared on the selected class. Tests declared on a base class do not run on the derived class. `CleanUpOnce` never runs if the hierarchy has no `SetupOnce`. Expect a warning for each case and each near-miss test signature by default, and an Error for each in strict mode.
- `[Skip("reason")]` reports Skipped and does not fail the run.
- Discovery and execution omit methods removed by class or method tags. Expect one line with the number removed and a default `dotnet test` exit code of 8 when no nodes remain. Include matches any tag in `JARIBU_FILTER_TAG` (a comma list). `JARIBU_EXCLUDE_TAG` omits a carrier after include. A blank variable is not a filter. A null filter inside a run does not read either variable.
- `[Input]` adds one node per attribute. Discovery and execution share that node's uid.
- `[Timeout]` rejects zero and negative milliseconds. A method budget limits that body. A class budget, or `TestRunner.DefaultHookTimeout`, limits hooks and session-fixture creation. A rejected attribute on a discovered method is an Error node, including when a class tag or a method tag misses. The message names the attribute, the run fails, and the process stays up. A class tag miss omits a healthy sibling. A healthy sibling on a method tag miss still runs.
- `Setup`, `CleanUp`, `SetupOnce`, and `CleanUpOnce` must be `public static Task` with no parameters. An invalid hook signature fails the class.
- A cleanup failure does not replace the body outcome. The run still fails.
- Cancelled counts as a failing state.
- An empty class fails unless `TestRunOptions.AllowEmpty` is set.
- `NullSink`, `TerminalSink`, and `MtpSink` reject a null node, class name, stats object, or result list. `SkipAttribute` and `TestTagAttribute` reject a null reason or tag. `[Input(null)]` is one null argument. Empty and whitespace skip reasons and tags stay valid.

## Out of scope

Performance comparison with other frameworks is task 040. Tautological-test detection is task 039. The .NET runfile cache is not a `TestRunner` responsibility.
