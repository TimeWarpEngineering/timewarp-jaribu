# Proposed architecture

- Snapshot: b64f65aa9 (identity in `scope.md`)
- Written by: claude-opus-5-6 / 7115fc6c-8287-4739-af59-0498cd23b47b (2026-12-26)
- Compare with the observed diagram in `architecture.md`. Edge numbers (E1 to E24) are the same as there. T and Q numbers
  refer to `recommendations.md`.

The package structure stays as it is: two shipped packages, with the adapter depending on the core. The review found no
forbidden edge, compiled cycle, or transitive leak. Most of the change is deletion, and the larger deletions wait for the
owner.

## Proposed

Solid arrows are project or package references. Dotted arrows are build-time, source-sharing, or metadata edges. Dashed
boxes depend on the question named in them.

```mermaid
flowchart TD
  subgraph shipped[Shipped packages]
    Core[TimeWarp.Jaribu]
    TP[TimeWarp.Jaribu.TestingPlatform]
  end
  subgraph packedtools[Packed inside TimeWarp.Jaribu]
    Analyzers[timewarp-jaribu-analyzers]
    Instrument["timewarp-jaribu-instrument (Q2)"]
  end
  subgraph tests[Tests]
    Runners[run-ci-tests, single-file tests]
    MtpTests[timewarp-jaribu-tests-mtp]
    Validation[mtp-validation]
    Fixture["tautology-fixture (Q2)"]
    AnalyzerFixture[tautology-analyzer-fixture]
    CoverageHosts[coverage-muxer-host, coverage-tool-fake]
    Consumer["packed-package consumer (new, T25)"]
  end
  subgraph tooling[Tooling]
    DevCli[tools/dev-cli]
    BenchIn[jaribu-in-process]
    BenchMtp["jaribu-mtp (Q4)"]
    BenchOther["fixie, tunit, xunit hosts (Q4)"]
    Generator[workload generator]
  end
  subgraph org[TimeWarp packages]
    Terminal[TimeWarp.Terminal]
    Amuru[TimeWarp.Amuru and Amuru.Tools]
    Nuru[TimeWarp.Nuru and Nuru.DevCli]
    Fixie["TimeWarp.Fixie (Q4)"]
  end
  MTP[Microsoft.Testing.Platform]

  TP -->|E1| Core
  TP -->|E2| MTP
  Core -->|E3| Terminal
  Core -->|"E4 (Q10)"| Amuru
  Core -.->|E5 analyzer, packed| Analyzers
  Core -.->|"E6 published, packed (Q2)"| Instrument
  Instrument -.->|"E7 names by string (Q2)"| Core
  Runners -->|E8| Core
  Runners -->|E9| TP
  Runners -->|"E10 (Q2)"| Fixture
  Runners -->|E11| Amuru
  Runners -.->|"analyzer (new, T14)"| Analyzers
  MtpTests -->|E12| TP
  MtpTests -->|"E13 (Q2)"| Fixture
  MtpTests -->|E8| Core
  MtpTests -.->|"analyzer (new, T14)"| Analyzers
  Validation -->|E14| TP
  Validation -->|E8| Core
  Fixture -->|"E8 (Q2)"| Core
  AnalyzerFixture -->|E8| Core
  AnalyzerFixture -.->|E15 analyzer| Analyzers
  CoverageHosts -->|E8| Core
  CoverageHosts -->|E16| Amuru
  Consumer -.->|"package that ships (new, T25)"| Core
  Consumer -.->|"package that ships (new, T25)"| TP
  MtpTests -.->|E17 compiles sources| DevCli
  Runners -.->|E17 compiles sources| DevCli
  TP -.->|E18 InternalsVisibleTo| Runners
  TP -.->|E18 InternalsVisibleTo| MtpTests
  DevCli -->|E19| Nuru
  DevCli -->|E19| Amuru
  DevCli -->|E19| Terminal
  BenchIn -->|E20| Core
  BenchIn -->|E21| Terminal
  BenchMtp -->|"E22 (Q4)"| TP
  BenchOther -->|"E23 (Q4)"| Fixie
  BenchIn -.->|E24 runs at build| Generator

  classDef conditional stroke-dasharray: 5 5
  class Instrument,Fixture,BenchMtp,BenchOther,Fixie conditional
```

As in the observed diagram, the reference from every project under `tests/` to TimeWarp.Terminal is left off.

## Changes that need no answer

| Change | Edges | Task | Findings |
|--------|-------|------|----------|
| Delete `run-tests.cs`, a runner that nothing starts, with its access to the adapter's internals | E8, E9, E10, and E18 each lose one member | T10 | RR-runner-tests-04 |
| Run Jaribu's analyzer on Jaribu's own tests | new, next to E15 | T14 | RR-runner-tests-02 |
| Build a small consumer against the package files that ship | new | T25 | RR-build-release-03, RR-tautology-06 |
| Take the release steps from `TimeWarp.Nuru.DevCli` instead of a local copy | E19 stays, and more code comes through it | T27, T28 | RR-build-release-06 |

## Changes that depend on an answer

| Question | If the change goes ahead | Edges removed or moved | Task | Findings |
|----------|--------------------------|------------------------|------|----------|
| Q2 | The instrumenter and `tautology-fixture` are deleted, so the core packs only the analyzer. The two-way contract between the core and the instrumenter ends | E6, E7, E10, E13, and the fixture's E8 | T34 | RR-tautology-07 |
| Q4 | Four benchmark hosts and their packages are deleted | E22, E23 | T38 | RR-benchmarks-06 |
| Q9 | The core no longer references Shouldly, which neither diagram shows | none shown | T45 | RR-runner-11 |
| Q10 | A third package holds telemetry export and the coverage relaunch. The core no longer references Amuru or the exporter | E4 moves to the new package | T46 | RR-run-artifacts-08 |

Q10 has no recommendation, so the diagram does not draw a third package. It would change rule I4, which allows exactly two
packages.

## Changes inside a package

These do not move an edge, but they change who owns a decision:

| Area | Today | Proposed | Task |
|------|-------|----------|------|
| Running a test, a hook, or a fixture's creation | Separate code starts, times, and judges each | One helper returns a closed outcome | T4 |
| Run settings | Up to 13 separate parameters | One `TestRunOptions` record, which the option parser builds | T16, T17 |
| Test session | Static counters shared by the whole process | An object that owns its fixtures and active runs | T20 |
| Run, skip, or reject a test | Decided separately in discovery and at several points in the run | One plan that both use | T32, after Q1 |

## Rules

All eight intended rules in `architecture.md` stay. Two would change with an answer: I7 ends if Q2 deletes the
instrumenter, and I4 changes if Q10 adds a package.

T25 adds a machine check that the shipped packages contain what they should. No dependency-direction check is proposed,
because no finding needs one.

Status: complete
