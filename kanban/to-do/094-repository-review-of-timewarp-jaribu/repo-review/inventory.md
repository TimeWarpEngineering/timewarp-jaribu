# Inventory

- Snapshot: b64f65aa9, branch master, clean checkout (identity in `scope.md`)
- Written by: claude-opus-5-6 / eee9ce30-2d82-462d-99d9-40d2484e83da
- Method: read every manifest, props and targets file, both workflows, the multi-file runners, and
  the Purpose and Design regions of `source/`, `tools/dev-cli/`, and `benchmarks/`. Public
  declarations came from `git grep`. Method bodies were not reviewed. Nothing was built or run.

Paths are relative to the source checkout.

## Projects and packages

Every project targets `net11.0` (`Directory.Build.props:18`) except the analyzer
(`netstandard2.0`). Versions are central (`Directory.Packages.props:4`). The package version is
`1.0.0-beta.27` (`source/Directory.Build.props:15`).

| Project | Kind | In `.slnx` | Owns |
|---------|------|:---:|------|
| `source/timewarp-jaribu` | Package `TimeWarp.Jaribu` | yes | Discovery, execution, hooks, fixtures, filters, sinks, coverage relaunch, telemetry, durations, tautology run modes |
| `source/timewarp-jaribu-testing-platform` | Package `TimeWarp.Jaribu.TestingPlatform` | yes | Microsoft.Testing.Platform (MTP) adapter: options, tree filter, node publishing, PDB locations |
| `source/timewarp-jaribu-analyzers` | Roslyn analyzer, not packable | yes | `JARIBU1001` to `JARIBU1004` compile-time tautology checks |
| `source/timewarp-jaribu-instrument` | Mono.Cecil console tool, not packable | yes | Weaves `TautologyProbe.Enter` and `Leave` into a compiled assembly |
| `tests/.../mtp-runner/timewarp-jaribu-tests-mtp.csproj` | Test host | yes | The CI-safe suite under `dotnet test` |
| `tests/timewarp-jaribu-mtp-validation` | Test host | yes | Intentional failures, driven by the out-of-process harness |
| `tests/.../tautology-fixture`, `tautology-analyzer-fixture` | Fixtures | yes | Subjects for prove mode and for the analyzer |
| `tests/.../coverage-muxer-host`, `coverage-tool-fake` | Fixtures | no | Hosts for the coverage relaunch tests |
| `benchmarks/fixie`, `tunit`, `xunit`, `jaribu/mtp`, `jaribu/in-process` | Benchmark hosts | no | One host per compared framework, plus the in-process BenchmarkDotNet host |

Runfiles: `tools/dev-cli/dev.cs` (the dev CLI, also published ahead of time as `bin/dev`),
`benchmarks/generator/generate-workloads.cs`, `run-ci-tests.cs`, `run-tests.cs`, and the
single-file tests, each of which also runs alone. There are no non-.NET manifests.

### What the packages contain

- `TimeWarp.Jaribu`: the library; the analyzer under `analyzers/dotnet/cs`
  (`timewarp-jaribu.csproj:61-73`); the published instrumenter under `tools/jaribu-instrument/`
  (`:26-47`); one targets file packed to both `build/` and `buildTransitive/` (`:48-57`); the
  repository `readme.md` and `logo.png` (`source/Directory.Build.props:26-27`).
- `TimeWarp.Jaribu.TestingPlatform`: the adapter library; props in `build/` for a direct reference;
  targets in `buildTransitive/` (`timewarp-jaribu-testing-platform.csproj:53-56`).

## Ownership inside `TimeWarp.Jaribu`

| Concern | Owner | Intent source |
|---------|-------|---------------|
| Entry points, registration, session wrap | `test-runner.cs`, `.registration.cs`, `.class-entry.cs`, `.summary.cs` | `test-runner.cs` Design |
| Class run and once-hooks | `test-runner.class-run.cs`, `.hooks.cs` | Design in each |
| One test and one row | `test-runner.method-run.cs`, `.single-test.cs` | Design in each |
| Timeout and cancellation | `test-runner.timeout.cs`, `.cancellation.cs` | Design in each |
| Cached reflection | `test-runner.metadata.cs`, `jaribu-attribute-read.cs` | Design in each |
| Selection by tag and name | `test-filter.cs` (internal) | "One filter ... shared by discovery and the class run" |
| Node identity | `test-case-identity.cs`, `input-row-order.cs`, `input-attribute-blob.cs` | Design in each |
| Session fixtures | `session-fixture.cs`, `.end.cs` | Design: host depth, run leases, generation, clear epoch |
| Output | `ITestResultSink`, `TerminalSink`, `NullSink` | `test-runner.cs` Design, "sink-based" |
| Coverage relaunch | `runfile-coverage*.cs` | Design in each |
| Spans and durations | `jaribu-telemetry*.cs`, `jaribu-durations.cs` | Design in each |
| Coverage and prove run modes | `tautology-*.cs` | Design in each; task 039 |

The run flow holds process-wide or ambient state in several owners: the registration lists, session
depth, run leases, clear epoch, and generation; the cancellation token; the hook-timeout scope; the
telemetry run depth; the durations class depth; the probe scope; and `TimeProvider`.

## Public surface

### `TimeWarp.Jaribu`

- `TestRunner`: `RegisterTests<T>`, `ClearRegisteredTests`, `RegisteredTestClasses`,
  `RegisterSessionFixture<T>`, `ClearRegisteredSessionFixtures`, `BeginTestSession`, two
  `EndTestSessionAsync` overloads, `DiscoverTests`, `DiscoverTestCases`, two `RunTestsAsync`
  overloads, `RunSingleTestAsync`, `RunTests<T>`, two `RunAllTests` overloads, `TimeProvider`,
  `DefaultHookTimeout`.
- `SessionFixture.GetAsync<T>`; `TestCaseIdentity` (uids, display names, case expansion);
  `TestHelpers`.
- Data: `TestNodeInfo`, `TestNodeState`, `TestRunStats`, `ReportedTestCase`, `TautologyFinding`,
  `TautologyOptions`, `RunfileCoverageOptions`.
- Sinks: `ITestResultSink`, `TerminalSink`, `NullSink`.
- Attributes: `Input`, `Skip`, `TestTag`, `Timeout`, `Proves`, `KnownTautology`, and four assembly
  markers in `tautology-assembly-attributes.cs`.
- Run modes: `TautologyProbe.Enter` and `Leave` (called by woven code), `TautologyReport`,
  `TautologyException`, `ProbeBrokenException`, `JaribuTelemetry`.
- Environment variables: `JARIBU_FILTER_TAG`, `JARIBU_EXCLUDE_TAG`, `JARIBU_DURATIONS`,
  `JARIBU_DURATIONS_PATH`, `JARIBU_COVERAGE` and its `_RESULTS`, `_MODULE_FILTER`, `_TOOL`,
  `_USER_TOOLS`, `_ACTIVE`, `_STATIC` forms, `JARIBU_PER_TEST_COVERAGE`, `JARIBU_PROVE`,
  `JARIBU_STRICT_TAUTOLOGY`, `JARIBU_REQUIRE_CLAIMS`. It also reads `TRACEPARENT`, `TRACESTATE`,
  and the standard `OTEL_*` variables its Design regions name.
- MSBuild properties: `JaribuInstrument`, `JaribuProbeAssembly`, `JaribuStrictTautology`,
  `JaribuRequireClaims`, `JaribuPerTestCoverage`.

### `TimeWarp.Jaribu.TestingPlatform`

- One public type, `TestingPlatformBuilderHook`; everything else is internal.
- MTP options: `--filter-tag`, `--exclude-tag`, `--filter-class`, `--filter-method`,
  `--strict-signatures`, `--allow-empty`, `--per-test-coverage`, `--prove`, `--strict-tautology`,
  `--require-claims`, and the platform's `--treenode-filter`.
- MSBuild: `EnableJaribuRunner`, and the properties the `build/` props set for a direct reference.

### Dev CLI

Routes declared here: `build`, `framework-compare`, `slow-tests`, `verify-samples`, `workflow`.
`TimeWarp.Nuru.DevCli` supplies the rest, including `test`, `benchmark`, `release`, and
`check-version`.

### Consumers

Seventeen other TimeWarp repositories on this machine name `TimeWarp.Jaribu` in a project, props, or
targets file outside `kanban/`: amuru, architecture, build-tasks, builder, contracts, dev-tools,
flow, ganda, heroicons, jenzi, multiavatar, muundo, nuru, pele, ramani, taratibu, terminal. Those
with a central pin use beta.20 to beta.25. Each checkout is
`~/worktrees/github.com/TimeWarpEngineering/<repo>/master`.

## Templates, generators, and emitted code

There is no `dotnet new` template and no Roslyn source generator. Code or output is produced in five
places:

- `benchmarks/generator/`: emits test workloads per framework into `benchmarks/generated/`, which is
  not in the snapshot. A reviewer reads the emitters.
- `source/timewarp-jaribu-instrument/`: rewrites IL. It finds `TimeWarp.Jaribu.TautologyProbe`,
  `Enter`, `Leave`, and `InstrumentedAssemblyAttribute` by string
  (`instrumenter.cs:26-28`, `:57-58`, `:150`, `:162-184`).
- `source/timewarp-jaribu/build/timewarp.jaribu.targets`: emits assembly attributes by type-name
  string (`:24-32`) and runs the instrumenter after `Compile`.
- The coverage relaunch writes a `dotnet-coverage` settings file (`runfile-coverage.settings.cs`).
- `jaribu-durations.cs` writes JSON that `tools/dev-cli/endpoints/slow-tests-report.cs` parses.

## Analyzers and enforcement in force

- Warnings are errors with `AnalysisMode` All (`Directory.Build.props:27-37`). `BannedSymbols.txt`
  bans `System.Console` and `ProcessStartInfo`.
- `TimeWarp.SourceGenerators` and `TimeWarp.Build.Tasks` run on every project that imports the root
  props (`Directory.Build.props:60-65`). `benchmarks/generator/` opts out with its own props.
- `ganda repo audit` overrides (`.editorconfig:474-481`): `buildTransitive` is exempt from kebab
  names, and two Roslyn pins have an SDK ceiling. Baselines: `readme.md` at 688 lines, and an
  analyzer-suppression baseline.

## Tests

The suite runs on Jaribu itself. `ci-safe-tests.props` lists 33 files, shared by `run-ci-tests.cs`,
`run-tests.cs`, and the MTP project. CI runs two legs from `ci-test-suite.cs`: the runfile, then
`dotnet test` on the MTP project. Ubuntu runs everything; macOS and Windows run only tests tagged for
that OS (`workflow.yml`, "Run CI pipeline").

Counts are lines that match `public static Task Name(` or its `async` form, nested fixtures
included, so they are not a test count.

| Folder under `single-file-tests/` | Matches | Covers |
|-----------------------------------|--------:|--------|
| `core/` | 500 | Runner, fixtures, filters, timeouts, coverage relaunch, telemetry, durations, tautology, release gate, slow tests |
| `mtp/` | 27 | Node identity, tree and tag filters, packed props, validation harness |
| `output/` | 25 | Terminal sink and diagnostics |
| `api/` | 21 | Structured results and registration |

The packed layout has one named behavioral test, `ClassLibrary_Should_StayALibrary`
(`testing-platform-props.transitive-consumer.cs:56`). `release-gate.decisions.cs` covers the release
decisions.

## Leads for boundary reviewers

These are observations from manifests and regions. None is a finding: each needs the owning reviewer
to read the code and decide.

| Boundary | Lead |
|----------|------|
| `runner` | `timewarp-jaribu.csproj:14` references Shouldly, and no file in `source/timewarp-jaribu/` uses it. It reaches consumers as a transitive dependency; no Design region says that is intended |
| `runner` | `test-runner.summary.cs:69` keeps the beta.15 `RunAllTests` signature as a forwarder. Check whether any caller remains |
| `runner` | Session depth, run leases, generation, and clear epoch together decide one lifecycle (`session-fixture.cs` Design). Weigh an explicit state machine |
| `testing-platform` | `mtp-review-cleanups.cs` uses `DevCli.Commands` and `ReleaseGate` (`:31`, `:206`) but has no `#:include` for `release-gate.cs`. The multi-file runners get that file from another test. Check that the file compiles alone |
| `testing-platform`, `tautology` | Two portable-PDB readers: `method-source-location.cs` and `tautology-location.cs` |
| `testing-platform` | The testing-platform hook item is written twice, in the `build/` props (`:36-39`) and the `buildTransitive/` targets (`:20-23`) |
| `testing-platform`, `runner` | `type-stem-identifier-attribute.cs` exists in both packages. Design explains the lack of a package reference, not the second copy |
| `tautology` | The probe contract between instrumenter and library is strings on one side. Check what fails when a name changes |
| `run-artifacts` | The durations JSON has a writer in the package and a reader in the dev CLI, with no shared type |
| `run-artifacts` | OpenTelemetry and the OTLP exporter are dependencies of every consumer of the core package |
| `build-release` | `agent.md` says a release packs and pushes. `workflow-command.cs` Design says it promotes the CI artifact and packs nothing |
| `runner-tests` | `test-plan.md` says `./bin/dev test` runs the CI runfile. `ci-test-suite.cs` Design says it runs that and the MTP project |
| `runner-tests` | `documentation/architecture.md` says Amuru is there for runfiles that shell out. The library itself uses it in `runfile-coverage.cs:143` |

Status: complete
