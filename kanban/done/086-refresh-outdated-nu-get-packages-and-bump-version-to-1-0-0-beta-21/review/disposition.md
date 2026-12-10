# Disposition — task 086

**Date:** 2026-12-10
**Outcome:** accepted-exceptions
**Rounds:** 1
**Final open count:** 0

## Summary

The diff does what the task asks: the five reported packages are pinned at their `To` versions in
`Directory.Packages.props`, and the package version is `1.0.0-beta.21`. No stale version strings
remain elsewhere. One nit (M1, benchmark build checked at the `startup` workload only) is accepted
as wontfix.

## Exception log

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M1 | nit | Benchmarks are dev-only and outside the solution. The attributes involved are core, stable APIs, and the bumps are minor/patch. The next `dev benchmark` run compiles every workload. | review oracle |

## Escalations

- None.
