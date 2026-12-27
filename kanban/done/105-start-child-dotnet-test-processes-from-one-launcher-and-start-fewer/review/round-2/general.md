# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 0fa12fb38bb0a5dc63bbf2692e9cdb743bd0968f..2a1c47fda6f46ffe40261a5212295307872decb9
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs:40

Opportunity. The harness Design region says each method has a longer [Timeout] than its child deadline, but the first launcher call in a process also waits for the shared build, which has its own four-minute deadline. Trigger: run mtp-validation-harness.cs standalone when the build takes over one minute and the first child then hangs. The method budget is 5 minutes, while build plus child can take 8. The same gap applies to ListTests (10 against 12 minutes) and mtp-tag-filter.cs (20 against 20) if either runs first. Impact: the runner reports a plain method timeout, and the launcher's TimeoutException with the child output is lost. No passing test is affected. Fix: add the build deadline to those method timeouts and mention the build in the Design region. Recurrence: derive the method timeouts from constants on ValidationLauncher. Wontfix rationale, unchanged in round 2: round 1 recorded the first harness method at 41 seconds including the build, the full suite legs build first in a NodeIdentity method that has no timeout, and only diagnostic text is lost. The second master merge did not touch these timeouts.

## Reviewer notes

I reviewed the delta from 851882fce to 2a1c47fda: merge commit 8d6bc0b, the task 113 test changes it brought in, and the updated kitchen record. I also reread the branch's test diff against origin/master.

The one conflict was in the Design region of mtp-validation-harness.cs. The resolution drops the obsolete SDK 10 comment and keeps the line saying both tag variables are cleared. The code matches both sides: IsHostSignatureWarning and its filter are gone, so AssertSameNodes compares every reported node, and all harness calls still go through ValidationLauncher. In mtp-node-identity.cs the exact zero-skipped assertion from task 113 is intact. No check was weakened. There are no conflict markers or references to the removed helper or the EnableJaribuRunner property outside the kanban folder.

Outside the kanban folder, the branch differs from the merged master only in this task's six test files, so the merge added no unrelated product change. The later origin/master commits touch only kanban files.

The goal restatement still matches the task and the approved durations expansion, so there is no misread to record. The recorded results cover the two test files the merge affected most directly. The tag filter file, the durations file and the full filtered suite are left to CI, which was still queued. M1 is unchanged and stays wontfix.
