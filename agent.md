# Agent.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

TimeWarp.Jaribu is a lightweight testing framework for single-file C# programs and scripts. It enables convention-based test discovery and execution for executable .cs files without heavy test frameworks.

Target framework: net11.0

## Build Commands

### Build the library
```bash
dev build
```

### Run tests
```bash
dev test

# Run via dotnet test (MTP mode, CI-safe set)
dotnet test tests/timewarp-jaribu/multi-file-runners/mtp-runner/
```

### Run individual test file
```bash
dotnet run tests/timewarp-jaribu/single-file-tests/core/test-runner.discovery.cs
```

### Benchmarks
```bash
./bin/dev benchmark list
./bin/dev benchmark run startup --base HEAD --samples 3 --warmup 1
./bin/dev framework-compare --runs 1 --workloads startup --hosts jaribu-runfile --skip-in-process
```

`benchmark run` prints one JSON verdict (`dev-benchmark/v1`). `framework-compare` writes a local cross-framework table and does not read a stored number. See `benchmarks/readme.md`.

## Architecture

### Sink-Based Architecture

Test output flows through `ITestResultSink` implementations, enabling pluggable output destinations:

```
TestRunner.RunTestsAsync(sink)
    ├── TerminalSink → Console output (dotnet run single-file)
    ├── MtpSink → IMessageBus → VS/Rider/dotnet test
    └── NullSink → Silent (testing/benchmarking)
```

### Core Types

- **TestNodeState** — Enum with 8 states aligned to MTP: Discovered, InProgress, Passed, Failed, Skipped, Timeout, Error, Cancelled
- **TestNodeInfo** — Record representing a single test result with Uid, DisplayName, State, Duration, Exception, Message, Parameters
- **TestRunStats** — Record with aggregated stats: ClassName, StartTime, Duration, PassedCount, FailedCount, SkippedCount, FilteredCount. FailedCount includes Failed, Error, Timeout, and Cancelled.
- **ITestResultSink** — Interface for receiving test lifecycle events (discovered, started, completed, run started/completed)

### Core Components

**TestRunner** ([source/timewarp-jaribu/test-runner.cs](source/timewarp-jaribu/test-runner.cs))
- Discovery runs public static `Task` tests declared on the selected class. Tests declared on a base class do not run on the derived class. `CleanUpOnce` never runs if the hierarchy has no `SetupOnce`. Both cases and near-miss signatures warn by default. `dotnet test` prints the warnings. `TestRunOptions.StrictSignatures` or `--strict-signatures` fails the run with one Error per method, including overloads. A method or case predicate that selects nothing omits those Error nodes.
- An empty class, and `RunAllTests` with no registered classes, fails unless `TestRunOptions.AllowEmpty` or `--allow-empty` is set. A method, method-predicate, or case filter skips that empty-class node
- Sink-based API: `RunTestsAsync<T>(sink)` and `RunTestsAsync(type, sink)`
- Backward-compatible API: `RunTests<T>()` and `RunAllTests()` use TerminalSink internally. They do not clear the runfile cache
- Filters tests by [Skip], [TestTag], `JARIBU_FILTER_TAG`, and `JARIBU_EXCLUDE_TAG`. Tags are free-form. An include matches any listed tag. Exclusions apply after inclusion. A blank variable is ignored. A null filter inside a run does not read the environment. Discovery and execution omit methods removed by class or method tags. The run reports the number removed once. By default, `dotnet test` exits 8 when no nodes remain. A rejected attribute on that method is an Error node, and the run fails
- `TestRunner.Skip(reason)` ends the current test body and reports Skipped with the given reason. CleanUp still runs.
- Supports parameterized tests via [Input] attributes
- Resolves Setup/CleanUp once per class with the same signature rule as SetupOnce/CleanUpOnce. An invalid hook signature fails the class
- Reports pass/fail counts and exit code (0 = all passed, 1 = any failed, none executed, or cancelled)

**Sinks** ([source/timewarp-jaribu/](source/timewarp-jaribu/))
- **TerminalSink** — Pretty console output with colored tables via TimeWarp.Terminal
- **NullSink** — Singleton silent sink for testing/benchmarking
- **MtpSink** ([source/timewarp-jaribu-testing-platform/mtp-sink.cs](source/timewarp-jaribu-testing-platform/mtp-sink.cs)) — Translates TestNodeInfo to MTP TestNodeUpdateMessage

**TestHelpers** ([source/timewarp-jaribu/test-helpers.cs](source/timewarp-jaribu/test-helpers.cs))
- FormatTestName: Converts PascalCase to readable format
- Uses Regex source generator for performance

### Test Attributes

- **[TestTag("tag")]**: Filter tests by tag (class or method level)
- **[Skip("reason")]**: Skip test execution
- **[Input(params)]**: Parameterized test data
- **[Timeout(ms)]**: Positive millisecond budget. On a method it limits that test. On a class, or via `TestRunner.DefaultHookTimeout`, it limits Setup, CleanUp, SetupOnce, CleanUpOnce, and session fixture creation. Zero, negative, and sub-millisecond `DefaultHookTimeout` values throw. A session-fixture create timeout is not sticky across classes.


### Single-File C# Scripts

This project uses .NET 11 single-file C# app features. Scripts use the shebang `#!/usr/bin/dotnet --` and file-based app directives:
- `#:package PackageName@Version` for NuGet packages
- `#:property PropertyName=Value` for MSBuild properties

Scripts in [tests/](tests/) directories use TimeWarp.Amuru for shell commands.

## Repository Structure

**Central Package Management**: `ManagePackageVersionsCentrally=true` and package versions are set in [Directory.Packages.props](Directory.Packages.props)

**Build Configuration**: [Directory.Build.props](Directory.Build.props) sets:
- TreatWarningsAsErrors=true
- Roslynator and Microsoft analyzers enabled

**Tests** organized in [tests/timewarp-jaribu/](tests/timewarp-jaribu/):
- `single-file-tests/` — Individual test scripts named `sut.action.cs` (e.g., `test-runner.discovery.cs`)
- `multi-file-runners/` — Aggregated runners (all tests, CI-safe subset, MTP integration)

## CI/CD

[.github/workflows/workflow.yml](.github/workflows/workflow.yml) triggers on:
- Pushes to `master` that match the workflow paths filter
- Pull requests to `master` or `feature/**`
- Release published
- Manual workflow_dispatch

Build and test pipeline (`dev workflow`):
1. Build the solution in Release configuration
2. CI-safe tests via [tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs](tests/timewarp-jaribu/multi-file-runners/ci-runner/run-ci-tests.cs), then `dotnet test` on the CI-safe MTP project
3. Ubuntu rebuilds and packs the projects after tests pass. On master, CI publishes the package artifact once Ubuntu and Windows both pass.

On release, `dev workflow` downloads the packages from the successful run for the tagged commit, verifies them and pushes them to NuGet.org.

Ubuntu runs the full CI suite. Windows sets `JARIBU_FILTER_TAG=windows` to run only Windows-tagged tests.

The separate [macos.yml](.github/workflows/macos.yml) workflow runs daily or on demand. It sets `JARIBU_FILTER_TAG=macos` to run only macOS-tagged tests and does not block publishing.

The CI runfile fails if no tests run. MTP also requires tests unless an include or exclude tag is active. A filter can match only the six suites that run exclusively in the CI runfile.

Both runners compile [tests/timewarp-jaribu/multi-file-runners/ci-safe-tests.props](tests/timewarp-jaribu/multi-file-runners/ci-safe-tests.props). Only `ci-runner/Directory.Build.props` adds the six child-process suites. Registered meta-tests pass. Intentional failures stay inside nested fixtures, or in `tests/timewarp-jaribu-mtp-validation/`. `dev test` runs the same two targets as CI. `dev test <file1> <file2> ...` (the shared TimeWarp.Nuru.DevCli command) runs only those runfiles, each alone and in order, with a PASS/FAIL line each, and exits 1 when any fails. It takes `--filter-tag` and `--exclude-tag`; `--filter`, `--filter-class` and `--filter-method` refuse the run. The runner is [tools/dev-cli/endpoints/ci-dev-test-runner.cs](tools/dev-cli/endpoints/ci-dev-test-runner.cs). The validation project is executed by the out-of-process harness in that suite, which compares reported node states to an expected table.

## Version Management

Package version is `<Version>` in [source/Directory.Build.props](source/Directory.Build.props). The root [Directory.Build.props](Directory.Build.props) sets the target framework and analyzers. It does not set the package version.

## Writing Tests

Test files use SUT_Action_Given_Should_Result naming convention:

```csharp
#!/usr/bin/env -S dotnet --

#region Purpose
// Tests for TestRunner discovery - validates method discovery via reflection
#endregion

#region Design
// Naming convention: SUT_Action_Given_Should_Result
// - Namespace = SUT (TestRunner_)
// - Class = Action + Given (Discovery_Given_)
// - Method = Scenario + Should + Result (BasicMethod_Should_BeDiscovered)
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TestRunner_
{
  [TestTag("Core")]
  public class Discovery_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Discovery_Given_>();

    public static async Task BasicMethod_Should_BeDiscovered()
    {
      1.ShouldBe(1);
      await Task.CompletedTask;
    }
  }
}
```

**File naming**: `sut.action.cs` (e.g., `test-runner.discovery.cs`)
**Location**: `tests/timewarp-jaribu/single-file-tests/{category}/`
