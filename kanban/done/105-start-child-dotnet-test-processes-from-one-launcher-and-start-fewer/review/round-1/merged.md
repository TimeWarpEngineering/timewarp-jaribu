# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e8b77e85c1478e753c2579ffd79d395d12ed2e40..851882fceb60501dc48bc6b656b3ef48c23cbe50
- Round: 1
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
- Location: tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs:41

Opportunity. The harness Design region says each method has a longer [Timeout] than its child deadline, but the first launcher call in a process now also waits for the shared build, which has its own four-minute deadline. Trigger: run mtp-validation-harness.cs standalone when the build takes over one minute and the first child then hangs. The method budget is 5 minutes, while build plus child can take 8. The same gap applies to ListTests (10 against 12 minutes) and mtp-tag-filter.cs (20 against 20) if either runs first. Impact: the runner reports a plain method timeout, and the launcher's TimeoutException with the child output is lost. No passing test is affected. Fix: add the build deadline to those method timeouts and mention the build in the Design region. Recurrence: derive the method timeouts from constants on ValidationLauncher. Wontfix rationale: the first harness method took 41 seconds including the build in the recorded post-merge run, the full suite legs build first in a NodeIdentity method that has no timeout, and only diagnostic text is lost.

## Reviewer summary

I reviewed task 105 at 851882fce against origin/master and found no blocking problems. One nit is recorded as wontfix.

The three MTP test files now use one launcher. It builds the validation project once per runner process, then runs each child with --no-build, a four-minute deadline and both tag variables set explicitly. I counted 28 child calls, which matches the record: 30 before, three duplicates removed, and one session test that arrived with the master merge. The exact node tables are unchanged, and the harness still checks what the deleted tests checked. The durations probe change stays within the approved scope expansion. The goal restatement matches the task, so there is no misread to record.

I ran no gates or targeted test commands. I read the diff, the recorded results and the existing duration files in artifacts/jaribu.

Remaining risk: the full `./bin/dev test --filter-tag Jaribu` pass (219 passed, 0 failed on each leg) predates the origin/master merge. After the merge, only the build, the three MTP files and the audit were rerun, so CI has to confirm the merged suite. The before and after timing covers only the runfile leg, because the original run failed before reaching the MTP leg. The record says so.

I added the review disposition to work.md and wrote review/disposition.md. Both are unstaged.
