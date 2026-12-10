# Round 1 — merged findings
**Date:** 2026-12-10
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues

### M1 — Severity: nit — Status: wontfix
- File: kanban/in-progress/086-refresh-outdated-nu-get-packages-and-bump-version-to-1-0-0-beta-21/task.md (`### How to validate`)
- Description: The benchmark build check covered only `BenchWorkload=startup` (one `[Test]` /
  `[Fact]`). The `fixtures` and `parameterized` workloads use TUnit `[Before]` / `[Arguments]` and
  xUnit `IClassFixture` / `IAsyncLifetime` / `[InlineData]`, which no recorded build or CI job compiles.
- Suggestion: For future test-framework bumps, also build one attribute-heavy workload.
- Source: general
- Disposition notes: wontfix, decided by the review oracle. The benchmark projects are dev-only,
  outside the solution, and do not ship in the package. The APIs in question are core, long-stable
  attributes and interfaces in both frameworks, and the bumps are minor/patch. Any break would show
  up on the next `dev benchmark` run, which compiles each workload. This does not justify a fix pass
  on a release-bump task.

## Duplicates / conflicts

- None (single reviewer).

## Evidence

- No screenshots were listed for this review; none viewed.
- Read-only checks: `git diff master...HEAD` on the two props files; `rg` across the repo
  (excluding `kanban/`, `obj/`, `bin/`) for `1.87.12`, `4.0.3`, `Amuru … 3.0.0-beta.13`, `11.0.100`,
  `1.0.0-beta.20` found no stale copies; `rg` over `benchmarks/generated/{tunit,xunit}/*` for the
  attribute counts behind M1. No build, test, or audit was run.
