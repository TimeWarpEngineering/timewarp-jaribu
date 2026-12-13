# Round 1 — merged findings
**Date:** 2026-12-13
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

<!-- none -->

## Duplicates / conflicts

- None (single reviewer).

## Evidence

- No screenshots were listed under `evidence/`; none viewed.
- Read commit `df4268c` (`Directory.Packages.props`, `source/Directory.Build.props`) and `task.md` at `829bad4` (before the implementer edit) against the current card.
- Read the versionless `PackageReference` sites in `source/timewarp-jaribu/timewarp-jaribu.csproj`, `tools/dev-cli/Directory.Build.props`, and `benchmarks/tunit/tunit-bench.csproj`, and the `#:include` list in `tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs`.
- Searched props, projects, and product sources for the previous pins (`3.0.0-beta.14`, `4.0.0-beta.22`, `1.90.6`, library `1.0.0-beta.22`). The only remaining `1.0.0-beta.22` in product props is `TimeWarp.SourceGenerators`, which this task does not bump. No build, test, or audit was run.
