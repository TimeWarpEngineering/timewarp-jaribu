# Repository review scope

- Trigger: ganda repo review (comprehensive), 2026-12-23
- Repository: TimeWarpEngineering/timewarp-jaribu
- Source checkout: /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-jaribu/master (branch master)
- Host task: 094 (kanban/to-do/094-repository-review-of-timewarp-jaribu)

## Snapshot identity

- Reviewed revision: b64f65aa9402296eba8a0a57215cedf0a31015ca
- Local change identity: e69de29bb2d1d6434b8b29ae775ad8c2e48c5391
- Excluded host folder: kanban/to-do/094-repository-review-of-timewarp-jaribu
- Host checkout (not the reviewed snapshot): /home/steve/worktrees/github.com/TimeWarpEngineering/timewarp-jaribu/task-094-repository-review-of-timewarp-jaribu at d1f782d126c56c3e59d64e3101bbaa0c1afae318

Identity and changed paths are the Flow 253 identity and per-path commands, run in the source
checkout with `<sha>` = the reviewed revision and `<host>` = the excluded host folder.

## Changed paths

- none

## Boundaries

Snapshot note: at inventory time the source checkout's `HEAD` was d1f782d. It differs from the
reviewed revision only by the excluded host folder's `task.md` (`git diff --stat b64f65aa9 HEAD`).
`git status --porcelain` was empty, so no finding rests on an uncommitted file.

One boundary is one unit. Risk order is review order: public API and correctness-critical code
first. Tests sit with the code they cover, except the runner's, which are large enough to be their
own boundary. File and line counts are tracked files at the snapshot (`wc -l`).

| # | Slug | Responsibility | Files | Lines |
|---|------|----------------|------:|------:|
| 1 | `runner` | Discovery, execution, hooks, session fixtures, cancellation, filters, identity, sinks: the core of `TimeWarp.Jaribu` | 35 | 5,719 |
| 2 | `testing-platform` | `TimeWarp.Jaribu.TestingPlatform` adapter, its packed props and targets, and its tests | 26 | 3,598 |
| 3 | `tautology` | Coverage and prove mode, the IL instrumenter, the analyzer, packed `build/` targets, and their tests | 33 | 3,508 |
| 4 | `run-artifacts` | Coverage relaunch, telemetry export, durations file, `dev slow-tests` (the durations reader), and their tests | 30 | 6,302 |
| 5 | `build-release` | dev CLI build, test, workflow and release path, CI workflow, git hooks, root MSBuild and package props | 41 | 3,626 |
| 6 | `runner-tests` | Tests of the runner, multi-file runners, and the shared user documentation | 45 | 10,544 |
| 7 | `benchmarks` | Workload generator with its emitted code, benchmark hosts, `dev framework-compare`, `dev benchmark` | 32 | 2,998 |

### Paths

Paths are relative to the source checkout. A more specific row wins over a glob in another row.

1. `runner`: `source/timewarp-jaribu/` except the files rows 3 and 4 name. That is
   `test-runner*.cs`, `session-fixture*.cs`, `test-filter.cs`, `test-case-identity.cs`,
   `test-helpers.cs`, `test-node-*.cs`, `test-run-stats.cs`, `reported-test-case.cs`,
   `input-*.cs`, `jaribu-attribute-read.cs`, `i-test-result-sink.cs`, `null-sink.cs`,
   `terminal-sink.cs`, `skip-attribute.cs`, `test-tag-attribute.cs`, `timeout-attribute.cs`,
   `type-stem-identifier-attribute.cs`, `global-usings.cs`, `timewarp-jaribu.csproj`.
2. `testing-platform`: `source/timewarp-jaribu-testing-platform/`,
   `tests/timewarp-jaribu/single-file-tests/mtp/`, `tests/timewarp-jaribu-mtp-validation/`.
3. `tautology`: `source/timewarp-jaribu-analyzers/`, `source/timewarp-jaribu-instrument/`,
   `source/timewarp-jaribu/tautology-*.cs`, `known-tautology-attribute.cs`, `proves-attribute.cs`,
   `probe-broken-exception.cs`, `source/timewarp-jaribu/build/`,
   `tests/timewarp-jaribu/tautology-fixture/`, `tests/timewarp-jaribu/tautology-analyzer-fixture/`,
   `tests/timewarp-jaribu/single-file-tests/core/test-runner.tautology*.cs`,
   `documentation/tautology.md`.
4. `run-artifacts`: `source/timewarp-jaribu/runfile-coverage*.cs`, `jaribu-telemetry*.cs`,
   `jaribu-durations.cs`, `tools/dev-cli/endpoints/slow-tests-*.cs`,
   `tests/timewarp-jaribu/coverage-muxer-host/`, `tests/timewarp-jaribu/coverage-tool-fake/`,
   and in `tests/timewarp-jaribu/single-file-tests/core/`: `test-runner.runfile-coverage*.cs`,
   `test-runner.telemetry*.cs`, `test-runner.durations.cs`, `slow-tests.report.cs`, and the
   fixtures `durations-probe.cs`, `runfile-coverage-probe.cs`, `signoz-slow-tests.json`,
   `telemetry-export-probe.cs`; `documentation/telemetry.md`.
5. `build-release`: root files (`Directory.Build.props`, `Directory.Packages.props`,
   `BannedSymbols.txt`, `.editorconfig`, `.envrc`, `.gitignore`, `global.json`,
   `timewarp-jaribu.slnx`, `license`, `agent.md`, `claude.md`, `glossary.md`), `msbuild/`,
   `source/Directory.Build.props`, `.githooks/`, `.tools/`, `.vscode/`,
   `.github/workflows/workflow.yml`, `documentation/developer/guides/releasing.md`,
   `tests/timewarp-jaribu/single-file-tests/core/release-gate.decisions.cs`, and
   `tools/dev-cli/` except the files rows 4 and 7 name.
6. `runner-tests`: the rest of `tests/` (`Directory.Build.props` files, `multi-file-runners/`,
   `single-file-tests/api/`, `single-file-tests/output/`, the rest of `single-file-tests/core/`,
   `test-plan.md`), plus `readme.md`, `skills/tw-jaribu/SKILL.md`, `documentation/architecture.md`.
7. `benchmarks`: `benchmarks/`, `.github/workflows/benchmark.yml`, `tools/dev-cli/benchmarks/`,
   and in `tools/dev-cli/endpoints/`: `benchmark-*.cs`, `framework-compare-command.cs`,
   `working-set-sampler.cs`.

### Outside every boundary

- `assets/` (8 files): images. `assets/logo.png` matters only as a packed file, which
  `build-release` checks through `source/Directory.Build.props:26`.
- `kanban/` (437 files at the source checkout's `HEAD`): task history. It is an intent source
  reached with `ganda why`, not code under review.

### Shared documentation

`readme.md`, `skills/tw-jaribu/SKILL.md`, and `documentation/architecture.md` describe every
package. `runner-tests` owns their coverage rows. Every other reviewer reads the sections about its
own boundary last, after the code, and reports drift there.

## Budgets

| Budget | Limit | Why |
|--------|------:|-----|
| Boundary reviews | 7 | Raised from the seeded 6. Six boundaries leave either the runner's tests or the benchmarks with no reviewer |
| Files per boundary reviewer | 45 | Raised from the seeded 40. The largest boundary, `runner-tests`, is 45 files |
| Challenge rounds | 2 | As seeded; the reference's cap |
| Debate iterations each | 3 | As seeded |
| Launcher units per run | 24 | As seeded. Inventory, seven boundaries, synthesis, two challenge rounds, disposition, and recommendations are 13 units with one challenger per round |

Files read outside the boundary (a neighbour's public surface, a consumer repository) do not count
against the file budget. A reviewer that stops early marks the rest `skipped`, reason `budget`.

Status: complete
