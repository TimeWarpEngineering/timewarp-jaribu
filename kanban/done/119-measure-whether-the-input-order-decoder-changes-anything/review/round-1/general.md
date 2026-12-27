# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1a1f3adc30bafe8ffee80c4b0a4a7b02d6b3734f..57a028328763a64d5fd819de002902c56858ae7c
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix


Opportunity. Two row counts in the measurement table in the kitchen work.md do not match the source. Trigger (produced): at Ganda d0b201e73, git grep finds 94 [Input] rows in tests/timewarp-ganda-tests (table: 97) and 9 in tests/timewarp-ganda-audit-tests (table: 6). Impact: the per-assembly record is wrong by three rows in opposite directions. The method counts (15 and 2), the 117 Ganda rows and the 165-row total match the source, so the decision to delete the decoder stands. Fix: use 94 and 9. Recurrence: paste probe output instead of retyping it. Wontfix rationale: the corrected numbers are recorded in work.md under Results, Review disposition, so a fix pass would add nothing.

## Reviewer notes

Reviewed the full diff against master, the two deleted files, the metadata cache, every caller of GetMethodMetadata, ExpandInputs and EnumerateReportedCases, the source-order test, the global usings, the suppression baseline, and the kitchen record.

Correctness: Inputs() returns the same reflected attribute instances the old code matched against, using the same GetCustomAttributes<InputAttribute>() call. ArgumentException and CustomAttributeFormatException are still captured in the metadata and rethrown on read, and TryReject still reports an InputAttribute rejection. Other exceptions still propagate uncached. The second weak-table cache is gone, leaving one owner for the rows.

Deletions: no reference to InputRowOrder remains in source, tests or docs. The System.Reflection.Metadata, PortableExecutable and CompilerServices usings still have users. The removed IL3000 baseline entry belonged to deleted code, so no check was weakened.

Task fit: the restated goal matches the task. The measurement covers both named repositories, and the probe bypassed the decoder's silent fallback. The order test asserts non-alphabetical source order and is named in the Design region of test-case-identity.cs. A text scan of both repositories confirmed 43 methods and 165 rows, but found two per-assembly row counts wrong (M1, nit, wontfix).

Recorded gates: a passing build, three focused test files and a passing audit cover the changed path. No full test run is recorded; CI covers that. No gate or probe was re-run in this review.
