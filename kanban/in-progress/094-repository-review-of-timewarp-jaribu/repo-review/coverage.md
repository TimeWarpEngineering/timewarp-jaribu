# Coverage

Statuses are `examined`, `sampled`, `skipped`, or `unverified`. Paths per boundary are in
`scope.md`. A boundary's reviewer replaces its row, and splits it when parts differ.

Challenge round 1 re-read the cited lines of the open findings. Area statuses are unchanged.
Round 2, disposition, and recommendations examined no new area. Not reviewed: `assets/` (skipped), and all but parts of `.gitignore` and
`suppression-baseline.json` (sampled).

| Area | Boundary | Status | Reason |
|------|----------|--------|--------|
| Runner core, 35 files | `runner` | examined | Read every file. Consumer repositories and runner tests were sampled to check findings |
| MTP adapter and its tests, 26 files | `testing-platform` | examined | Read every file. The test platform, the SDK, and consumer repositories were sampled to check findings |
| Tautology modes, instrumenter, analyzer, 33 files | `tautology` | examined | Read every file. Runner and adapter call sites and consumer repositories were sampled to check findings |
| Coverage relaunch, telemetry, durations, slow tests, 30 files | `run-artifacts` | examined | Read every file. Runner call sites and consumer repositories were sampled to check findings. No live SigNoz query was permitted |
| Build, CI, and release, all but the next row, 39 files | `build-release` | examined | Read every file. The shared DevCli package, recorded CI runs, and sibling repositories were sampled to check findings |
| `.gitignore` and `suppression-baseline.json` | `build-release` | sampled | Read the repository-specific end of the first and the start of the second |
| Runner tests and shared documentation, 45 files | `runner-tests` | examined | Read every file. Runner source, the analyzer, `ci-test-suite.cs`, one recorded CI run, and consumer repositories were sampled to check findings |
| Benchmarks, 32 files | `benchmarks` | examined | Read every file. Emitted workloads, runner telemetry and durations code, the shared benchmark runner, and nightly runs were sampled to check findings |
| `assets/`, 8 files | none | skipped | Images; only the packed `logo.png` path matters, under `build-release` |
| `kanban/`, 437 files | none | skipped | Task history, used as an intent source through `ganda why` |
