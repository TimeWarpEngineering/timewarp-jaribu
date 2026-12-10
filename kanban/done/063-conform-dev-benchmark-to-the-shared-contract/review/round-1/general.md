# Round 1 — general
**Date:** 2026-12-10
**Scope reviewed:** branch vs merge-base ec7309b (same as framework). Read every changed product file, the call sites of `TestRunner.DiscoverTests`, the workflow `defaults`, and the kitchen `## Results` / `### How to validate` record.

## Summary

The change moves Jaribu onto the shared `dev benchmark` plumbing. `tools/dev-cli/benchmarks/jaribu-benchmarks.cs` registers six `ReportedMetricBenchmark` names (`startup`, `volume-1k`, `volume-10k`, `parameterized`, `async-1k`, `fixtures`) that start `benchmarks/jaribu/in-process` with `--metric <name>` and read `ns=`. The in-process project now runs the workload generator in a `BeforeTargets="CoreCompile"` target and adds the generated sources inside that target. A fresh base worktree can therefore compile. The old top-level `benchmark` route is renamed to `framework-compare`. The committed `benchmarks/results/*.md` files are deleted and the folder is gitignored. The nightly workflow runs `benchmark run startup --base HEAD` under pwsh (the workflow default shell), writes the JSON to an artifact, and throws only on a non-zero exit. Docs (`benchmarks/readme.md`, `agent.md`, `readme.md`) describe list, run, and `framework-compare`.

The perf-sweep edit (2e88220) is one component. `TestCaseIdentity.HasDiscoveredOverload` used to rescan `DiscoverTests(type)` for every test, so the cost was quadratic for a large class. It now caches the set of overloaded names per `Type` in a static `ConcurrentDictionary<Type, FrozenSet<string>>`. `DiscoverTests` is pure reflection over public static methods and reads no filter or ambient state, so the cached answer cannot go stale. The repo does not use a collectible `AssemblyLoadContext`, so keying on `Type` does not leak. A racing `GetOrAdd` factory computes the same set twice and does no harm. The members are private, so the public API does not change. The recorded `win` (ratio 0.0741, noise band 0.0458 on `volume-10k`) is consistent with removing a quadratic scan.

Risk is low. I found no defects.

## Record check

- Build: `./bin/dev build` recorded as pass.
- Tests: the two runfiles that cover the changed identity logic are recorded as pass. `test-runner.case-display.cs` covers `Overloads_Should_KeepDistinctUids` and `GenericOverloads_Should_UseParameterTypeNames`. `test-runner.filter-parity.cs` is the other. The full `./bin/dev test` suite is not in the record. The changed behavior is covered directly, and CI runs the full set before the host merges, so I did not raise a finding for this.
- Contract smoke: `benchmark list` and `benchmark run startup --base HEAD` are recorded (exit 0, `dev-benchmark/v1`, verdict `noise`). The `volume-10k` run against base 3cac37a (the build-time generation path in a fresh worktree) is recorded with verdict `win`.

## Goal restatement vs task

The restatement matches the task: list, run with `--base`, a JSON verdict, nightly off the PR path with no stored-number comparison, docs, and the second manual run. Keeping the cross-framework table as `framework-compare` is a fair reading of "move its benchmarks onto the shared plumbing", because that table is a cross-framework ranking and not a base-versus-head cost. I found no misread.

## Issues

None.
