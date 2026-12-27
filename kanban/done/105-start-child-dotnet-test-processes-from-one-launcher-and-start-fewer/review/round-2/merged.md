# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0fa12fb38bb0a5dc63bbf2692e9cdb743bd0968f..2a1c47fda6f46ffe40261a5212295307872decb9
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs:40

Opportunity. The harness Design region says each method has a longer [Timeout] than its child deadline, but the first launcher call in a process also waits for the shared build, which has its own four-minute deadline. Trigger: run mtp-validation-harness.cs standalone when the build takes over one minute and the first child then hangs. The method budget is 5 minutes, while build plus child can take 8. The same gap applies to ListTests (10 against 12 minutes) and mtp-tag-filter.cs (20 against 20) if either runs first. Impact: the runner reports a plain method timeout, and the launcher's TimeoutException with the child output is lost. No passing test is affected. Fix: add the build deadline to those method timeouts and mention the build in the Design region. Recurrence: derive the method timeouts from constants on ValidationLauncher. Wontfix rationale, unchanged in round 2: round 1 recorded the first harness method at 41 seconds including the build, the full suite legs build first in a NodeIdentity method that has no timeout, and only diagnostic text is lost. The second master merge did not touch these timeouts.

## Reviewer summary

Round 2 reviewed the change since round 1 (851882fce to 2a1c47fda), which is the second origin/master merge that brought in task 113. I found no new problems. M1, the timeout margin nit, is unchanged and stays wontfix.

The only conflict was in the Design region of mtp-validation-harness.cs. The resolution keeps both sides: task 113's removal of the ignored signature-warning node, so every reported node is compared exactly, and this task's shared launcher with both tag variables cleared. Task 113's stricter check for zero skipped nodes in mtp-node-identity.cs also survived. Outside the kanban folder, the branch differs from the merged master only in this task's six test files.

I ran no build, tests, audit or targeted test commands. I read the diff, the recorded results and the PR's CI status. The record for this merge shows the build passing, the harness at 6/6, node identity at 9/9 and the audit with 0 failures.

Remaining risk: mtp-tag-filter.cs, test-runner.durations.cs and the full `./bin/dev test --filter-tag Jaribu` suite were not rerun after this merge, so CI has to confirm them. When I checked, the CI run on PR #107 (https://github.com/TimeWarpEngineering/timewarp-jaribu/actions/runs/52068755316) was still queued on all three platforms, for commit 8d6bc0b. The commit after it, 2a1c47fda, is a kanban landing commit.

I updated the review disposition in work.md and review/disposition.md. Both are unstaged.
