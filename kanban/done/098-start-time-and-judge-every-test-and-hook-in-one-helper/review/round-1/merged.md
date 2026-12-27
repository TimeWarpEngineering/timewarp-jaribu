# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 29e7992d7dc653251f1b55f27492f73dfd416747..bc5956664826f71bdeeaca1db1c8cb216f0c0fba
- Round: 1
- Axis: merged
- Reviewer: reviewer-grok (grok-4.7)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

No findings.

## Reviewer summary

Round 1 review of bc5956664826f71bdeeaca1db1c8cb216f0c0fba (task 098, general, effort 3). The branch matches the task and the goal restatement: one invoke helper stamps the clock before Invoke, waits only on the time left, and is used for the body, hooks, and CreateAsync. A synchronous body that overruns its budget is Timeout, a missing Task is Error, and one InvocationOutcome maps to the node state. FailureMark and the hook lookup by name are gone, and the Design region still says a blocked thread cannot be interrupted. Recorded build, the eight named runfiles, and audit cover the change; those gates were not re-run. A small AsyncLocal probe checked whether a nested fixture invoke could hide a fixture failure from the enclosing catch; the caller context is restored after await, so the exception-identity map still classifies fixture failures as Error and create timeouts as Timeout. No findings. Disposition is clean, recorded in the kitchen Results and Session.
