# Coverage

Statuses are `examined`, `sampled`, `skipped`, or `unverified`. Paths per boundary are in
`scope.md`. A boundary's reviewer replaces its row, and splits it when parts differ.

| Area | Boundary | Status | Reason |
|------|----------|--------|--------|
| Runner core, 35 files | `runner` | examined | Read every file. Consumer repositories and runner tests were sampled to check findings |
| MTP adapter and its tests, 26 files | `testing-platform` | examined | Read every file. The test platform, the SDK, and consumer repositories were sampled to check findings |
| Tautology modes, instrumenter, analyzer, 33 files | `tautology` | examined | Read every file. Runner and adapter call sites and consumer repositories were sampled to check findings |
| Coverage relaunch, telemetry, durations, slow tests, 30 files | `run-artifacts` | examined | Read every file. Runner call sites and consumer repositories were sampled to check findings. No live SigNoz query was permitted |
| Build, CI, and release, 41 files | `build-release` | unverified | Boundary review not started. Inventory read the root manifests, `workflow.yml`, and source regions |
| Runner tests and shared documentation, 45 files | `runner-tests` | unverified | Boundary review not started. Inventory read the props files, two runners, `test-plan.md`, and `documentation/architecture.md` |
| Benchmarks, 32 files | `benchmarks` | unverified | Boundary review not started. Inventory read the project files, `benchmark.yml`, and source regions |
| `assets/`, 8 files | none | skipped | Images; only the packed `logo.png` path matters, under `build-release` |
| `kanban/`, 437 files | none | skipped | Task history, used as an intent source through `ganda why` |
