# Architecture: observed and intended

- Snapshot: b64f65aa9 (identity in `scope.md`)
- Written by: claude-opus-5-6 / eee9ce30-2d82-462d-99d9-40d2484e83da

Paths are relative to the source checkout. The proposed diagram is a later output
(`proposed-architecture.md`).

## Observed

Solid arrows are project or package references. Dotted arrows are build-time, source-sharing, or
metadata edges that no compiled reference carries.

```mermaid
flowchart TD
  subgraph shipped[Shipped packages]
    Core[TimeWarp.Jaribu]
    TP[TimeWarp.Jaribu.TestingPlatform]
  end
  subgraph packedtools[Packed inside TimeWarp.Jaribu]
    Analyzers[timewarp-jaribu-analyzers]
    Instrument[timewarp-jaribu-instrument]
  end
  subgraph tests[Tests]
    Runners[run-ci-tests, run-tests, single-file tests]
    MtpTests[timewarp-jaribu-tests-mtp]
    Validation[mtp-validation]
    Fixture[tautology-fixture]
    AnalyzerFixture[tautology-analyzer-fixture]
    CoverageHosts[coverage-muxer-host, coverage-tool-fake]
  end
  subgraph tooling[Tooling]
    DevCli[tools/dev-cli]
    BenchIn[jaribu-in-process]
    BenchMtp[jaribu-mtp]
    BenchOther[fixie, tunit, xunit hosts]
    Generator[workload generator]
  end
  subgraph org[TimeWarp packages]
    Terminal[TimeWarp.Terminal]
    Amuru[TimeWarp.Amuru and Amuru.Tools]
    Nuru[TimeWarp.Nuru and Nuru.DevCli]
    Fixie[TimeWarp.Fixie]
  end
  MTP[Microsoft.Testing.Platform]

  TP -->|E1| Core
  TP -->|E2| MTP
  Core -->|E3| Terminal
  Core -->|E4| Amuru
  Core -.->|E5 analyzer, packed| Analyzers
  Core -.->|E6 published, packed| Instrument
  Instrument -.->|E7 names by string| Core
  Runners -->|E8| Core
  Runners -->|E9| TP
  Runners -->|E10| Fixture
  Runners -->|E11| Amuru
  MtpTests -->|E12| TP
  MtpTests -->|E13| Fixture
  MtpTests -->|E8| Core
  Validation -->|E14| TP
  Validation -->|E8| Core
  Fixture -->|E8| Core
  AnalyzerFixture -->|E8| Core
  AnalyzerFixture -.->|E15 analyzer| Analyzers
  CoverageHosts -->|E8| Core
  CoverageHosts -->|E16| Amuru
  MtpTests -.->|E17 compiles sources| DevCli
  Runners -.->|E17 compiles sources| DevCli
  TP -.->|E18 InternalsVisibleTo| Runners
  TP -.->|E18 InternalsVisibleTo| MtpTests
  DevCli -->|E19| Nuru
  DevCli -->|E19| Amuru
  DevCli -->|E19| Terminal
  BenchIn -->|E20| Core
  BenchIn -->|E21| Terminal
  BenchMtp -->|E22| TP
  BenchOther -->|E23| Fixie
  BenchIn -.->|E24 runs at build| Generator
```

Every project under `tests/` also references TimeWarp.Terminal (`tests/Directory.Build.props:32`).
That edge is left off the diagram to keep it readable.

### Edges

| Edge | Reference |
|------|-----------|
| E1 | `source/timewarp-jaribu-testing-platform/timewarp-jaribu-testing-platform.csproj:42` |
| E2 | same file `:40-41`. In the edge set because `ITestApplicationBuilder` is in a public signature, `testing-platform-builder-hook.cs:16` |
| E3 | `source/timewarp-jaribu/timewarp-jaribu.csproj:17` |
| E4 | same file `:15-16` |
| E5 | same file `:18-21` (analyzer reference) and `:61-73` (packed) |
| E6 | same file `:26-47` (publish and pack); `source/timewarp-jaribu/build/timewarp.jaribu.targets:12-17`, `:42-50`, `:68` (build and run) |
| E7 | `source/timewarp-jaribu-instrument/instrumenter.cs:57-58`, `:162-184` |
| E8 | `tests/Directory.Build.props:31`, inherited by every project under `tests/`; `#:project` line 2 of each single-file test, `run-ci-tests.cs:2`, `run-tests.cs:2` |
| E9 | `tests/timewarp-jaribu/multi-file-runners/ci-runner/Directory.Build.props:17`; `run-tests.cs:4`; `test-runner.tautology.cs:3`; `mtp-node-identity.cs:3`; `mtp-review-cleanups.cs:3` |
| E10 | `run-ci-tests.cs:3`; `run-tests.cs:3`; `test-runner.tautology.cs:4` |
| E11 | `tests/timewarp-jaribu/multi-file-runners/ci-runner/Directory.Build.props:18` |
| E12, E13 | `tests/timewarp-jaribu/multi-file-runners/mtp-runner/timewarp-jaribu-tests-mtp.csproj:38`, `:39` |
| E14 | `tests/timewarp-jaribu-mtp-validation/timewarp-jaribu-mtp-validation.csproj:6` |
| E15 | `tests/timewarp-jaribu/tautology-analyzer-fixture/tautology-analyzer-fixture.csproj:10-13` |
| E16 | `tests/timewarp-jaribu/coverage-tool-fake/coverage-tool-fake.csproj:6` |
| E17 | `timewarp-jaribu-tests-mtp.csproj:15-17`; `release-gate.decisions.cs:3`; `slow-tests.report.cs:3-4` |
| E18 | `timewarp-jaribu-testing-platform.csproj:28-37`, omitted when `JaribuExposeInternals` is `false` |
| E19 | `tools/dev-cli/Directory.Build.props:26-30` |
| E20, E21 | `benchmarks/jaribu/in-process/jaribu-in-process.csproj:13`, `:12` |
| E22 | `benchmarks/jaribu/mtp/jaribu-mtp.csproj:10` |
| E23 | `benchmarks/fixie/fixie-bench.csproj:12`. Only the Fixie host references a TimeWarp package |
| E24 | `benchmarks/jaribu/in-process/jaribu-in-process.csproj:18-22` |

Two TimeWarp packages apply to every project that imports the root props and are left off the
diagram: `TimeWarp.Build.Tasks` (`Directory.Build.props:61`) and `TimeWarp.SourceGenerators`
(`:64`), both `PrivateAssets="all"`.

Core also references Shouldly, OpenTelemetry, and the OTLP exporter
(`timewarp-jaribu.csproj:12-14`). No type from them appears in a public signature, so they are not
candidate leaks and are off the diagram.

### Cycles

- **Compiled references:** none. E1 is the only project reference between the two packages, and
  core has none back.
- **Core and instrumenter (E6, E7):** core packs and runs the instrumenter, and the instrumenter
  names core types by string. This is a two-way contract with no compiled cycle. `tautology` should
  check how a mismatch shows up.
- **Across repositories:** core depends on Terminal and Amuru, and Amuru 3.0.0-beta.18 depends on
  Ramani (its package manifest). Those three repositories also consume `TimeWarp.Jaribu`. The role
  of those references was not read, so this is a release-order fact to weigh, not a finding.

### Transitive leaks

None found in the edge set.

- `ITerminal` (TimeWarp.Terminal) is in public signatures: `terminal-sink.cs:16`,
  `test-helpers.cs:27-39`, `tautology-report.cs:41`, and `test-runner.summary.cs:35`, `:73`, `:89`.
  The reference at `timewarp-jaribu.csproj:17` is not private, so it flows to consumers.
- `ITestApplicationBuilder` (MTP) is in one public signature. The reference at
  `timewarp-jaribu-testing-platform.csproj:40` is not private either.

## Intended

Rules come only from enforced constraints, Design or Purpose regions, and task kitchens.

| # | Rule | Intent source | Holds in the edge set | Machine check |
|---|------|---------------|-----------------------|---------------|
| I1 | The adapter does not call core internals | `jaribu-test-framework.cs:37` Design | yes | Existing: the compiler. Core grants no `InternalsVisibleTo` |
| I2 | A released library grants no `InternalsVisibleTo` | `release-gate.cs:13` Design; task 055 | yes, by release-time property | Existing: `ReleaseGate.RequireNoInternalsVisibleTo`, covered by `release-gate.decisions.cs` |
| I3 | A project that reaches the adapter only transitively is not turned into a test application | `buildTransitive/` targets header; csproj comment `:45-52` | behavior, not an edge | Existing: `ClassLibrary_Should_StayALibrary` |
| I4 | Exactly two packages ship: `TimeWarp.Jaribu` and `TimeWarp.Jaribu.TestingPlatform` | `release-gate.cs` Design; task 049 | yes; the analyzer and instrumenter set `IsPackable` to `false` | Existing: `PackageIds_Should_BeTheTwoReleasePackages` and the release gate |
| I5 | All output goes through a sink or an injected `ITerminal`, not `System.Console` | `test-runner.cs` Design; `BannedSymbols.txt:1` | not an edge | Existing: the banned-API analyzer. `.editorconfig:19-20` exempts only the generated `bench-probe.g.cs` |
| I6 | Child processes start through Amuru, not `ProcessStartInfo` | `BannedSymbols.txt:2` | yes, E4 | Existing: the same analyzer, same exemption |
| I7 | Instrumentation is opt-in, and a normal run with an instrumented build stays quiet | `timewarp.jaribu.targets` header; `tautology-probe.cs` Design | behavior | `tautology` names the covering test, or records a gap |
| I8 | The generator is the only writer of benchmark workloads | `generate-workloads.cs:17` Design | yes, E24 | None found. `benchmarks` decides whether one is worth proposing |

### Intended diagram

```mermaid
flowchart TD
  TP[TimeWarp.Jaribu.TestingPlatform] -->|public API only, I1| Core[TimeWarp.Jaribu]
  Core -.->|packs, opt-in, I4 I7| Instrument[instrumenter]
  Core -.->|packs, I4| Analyzers[analyzers]
  TP -.->|test builds only, I2| Tests[tests]
```

### Observed against intended

No forbidden edge, compiled cycle, or transitive leak was found.

### Evidence gaps

No intent source answers these. Checked: Design and Purpose regions in `source/`, project file
comments, the audit check list, tests, and `ganda why` on both package project files.

| Gap | Question | Where the rule would live |
|-----|----------|---------------------------|
| G1 | May core ever reference Microsoft.Testing.Platform? Today it does not, and nothing states the rule | A Design comment in `timewarp-jaribu.csproj`, plus a Ramani `PackageConformance.Check` test on observed edges |
| G2 | Is Shouldly a deliberate gift to consumers of the core package, or a leftover? | The same project file |
| G3 | Should the OTLP exporter and Amuru.Tools be dependencies of every consumer, or of an optional package? Task 071 explains why the spans exist, not why the exporter lives in core | The same project file, or `jaribu-telemetry.export.cs` Design |
| G4 | May tests compile dev CLI sources (E17)? | `tests/timewarp-jaribu/multi-file-runners/ci-safe-tests.props` comment |

`ganda repo audit --list-checks` lists no dependency-direction check, and no tracked file outside
`kanban/` uses `PackageConformance`. A check for G1 would be new.

## Documentation compared with both diagrams

Read last, for edges only.

- `documentation/architecture.md` agrees that the adapter exposes one public type and that core
  references Shouldly, Terminal, Amuru, and OpenTelemetry. It gives Amuru's purpose as "runfiles
  that shell out", while core uses Amuru itself (`runfile-coverage.cs:143`). It does not mention the
  packed analyzer or instrumenter in its package section.
- Both points, and the drift leads in `inventory.md`, are for the owning boundary to confirm and
  number. No finding ID is assigned here.

Status: complete
