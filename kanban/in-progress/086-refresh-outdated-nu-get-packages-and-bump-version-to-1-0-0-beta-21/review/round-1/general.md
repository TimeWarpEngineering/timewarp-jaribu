# Round 1 — general
**Date:** 2026-12-10
**Scope reviewed:** branch `task/086-refresh-outdated-nu-get-packages-and-bump-version` vs `master`
(`Directory.Packages.props`, `source/Directory.Build.props`, task.md move), plus the task's
`## Results` / `### How to validate` record.

## Summary

The change pins the five packages from the brief at the `To` versions (TimeWarp.Amuru and
TimeWarp.Amuru.Tools 3.0.0-beta.14, Microsoft.CodeAnalysis.NetAnalyzers 11.0.101, TUnit 1.90.6,
xunit.v3.mtp-v2 4.0.4) in `Directory.Packages.props` only, and moves `<Version>` in
`source/Directory.Build.props` to `1.0.0-beta.21` (hyphen suffix, as required). A repo-wide search
found no other copy of the old versions (no `#:package` pins, no readme or changelog mention).
The implementer restatement matches the task; no misread. Risk is low. The only gap is that the
benchmark build was recorded for the `startup` workload only.

## Issues

### Issue 1 — Severity: nit
- File: kanban/in-progress/086-refresh-outdated-nu-get-packages-and-bump-version-to-1-0-0-beta-21/task.md (`### How to validate`)
- Description: The TUnit (1.87.12 → 1.90.6) and xunit.v3.mtp-v2 bumps were checked by building
  `tunit-bench.csproj` and `xunit-bench.csproj` at `-p:BenchWorkload=startup` only. That workload
  compiles a single `[Test]` / `[Fact]`. The `fixtures` and `parameterized` workloads use
  `[Before(...)]`, `[Arguments(...)]`, `IClassFixture`, `IAsyncLifetime`, `[Theory]`/`[InlineData]`,
  which the recorded build does not compile. The benchmark projects are not in
  `timewarp-jaribu.slnx`, so CI does not compile them either.
- Suggestion: When a test-framework bump lands, build one attribute-heavy workload (`fixtures` or
  `parameterized`) as well as `startup`.
- Status: open
