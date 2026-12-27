# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e8b77e85c1478e753c2579ffd79d395d12ed2e40..851882fceb60501dc48bc6b656b3ef48c23cbe50
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs:41

Opportunity. The harness Design region says each method has a longer [Timeout] than its child deadline, but the first launcher call in a process now also waits for the shared build, which has its own four-minute deadline. Trigger: run mtp-validation-harness.cs standalone when the build takes over one minute and the first child then hangs. The method budget is 5 minutes, while build plus child can take 8. The same gap applies to ListTests (10 against 12 minutes) and mtp-tag-filter.cs (20 against 20) if either runs first. Impact: the runner reports a plain method timeout, and the launcher's TimeoutException with the child output is lost. No passing test is affected. Fix: add the build deadline to those method timeouts and mention the build in the Design region. Recurrence: derive the method timeouts from constants on ValidationLauncher. Wontfix rationale: the first harness method took 41 seconds including the build in the recorded post-merge run, the full suite legs build first in a NodeIdentity method that has no timeout, and only diagnostic text is lost.

## Reviewer notes

I reviewed the new launcher, the three MTP test files, the durations probe, the MTP runner project, the CI runner compile set, the validation project's session fixture and the kitchen record.

RR-testing-platform-02: every validation child now gets explicit JARIBU_FILTER_TAG and JARIBU_EXCLUDE_TAG values, blank unless the call sets them, and a four-minute deadline. The runner treats blank values as no filter. The session log variable is also blank by default, which keeps the session classes out of the exact discovery tables.

RR-testing-platform-09: a lazy task builds the validation project once per process, and a failed build throws with its output. Build and test both use the default configuration, so --no-build finds the built output. There are 28 child calls: 7 in the harness, 17 in node identity and 4 in the tag filter. The deleted Basic listing and the two PassingPath runs are covered by the harness's exact tables, and the three negative assertions from the deleted run moved into the harness. No check was weakened.

Compile wiring is correct: runfiles use #:include, the CI runner removes duplicate sources, and the MTP project lists the launcher once.

The goal restatement matches the task and the approved durations expansion. The recorded results cover the change, except that the full filtered suite was not rerun after the master merge, which is left to CI. The one finding is a timeout margin nit, accepted as wontfix.
