# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1a1f3adc30bafe8ffee80c4b0a4a7b02d6b3734f..57a028328763a64d5fd819de002902c56858ae7c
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

Opportunity. Two row counts in the measurement table in the kitchen work.md do not match the source. Trigger (produced): at Ganda d0b201e73, git grep finds 94 [Input] rows in tests/timewarp-ganda-tests (table: 97) and 9 in tests/timewarp-ganda-audit-tests (table: 6). Impact: the per-assembly record is wrong by three rows in opposite directions. The method counts (15 and 2), the 117 Ganda rows and the 165-row total match the source, so the decision to delete the decoder stands. Fix: use 94 and 9. Recurrence: paste probe output instead of retyping it. Wontfix rationale: the corrected numbers are recorded in work.md under Results, Review disposition, so a fix pass would add nothing.

## Reviewer summary

Round 1 review of task 119 at 57a0283: the decoder deletion is sound and no finding is open. One nit is recorded as wontfix.

The change deletes input-row-order.cs and input-attribute-blob.cs. Discovery and execution now read [Input] rows from the runner's existing method metadata cache. No references to the deleted code remain, and the remaining metadata usings are still needed by tautology-location.cs and test-runner.diagnostics.cs. Attribute rejections are still captured once and rethrown. The IL3000 suppression baseline entry went away with the code it covered.

The task asked for a source-order test. The existing InputOrder_Should_FollowSourceOrder test covers it: it expects b before a and Blue before Red, which is not alphabetical order.

I checked the measurement inventory against source with a separate text scan. It matches on 43 methods and 165 rows in total. Two Ganda per-assembly row counts in the Notes table are wrong by three in opposite directions, so the total and the conclusion are unaffected (M1). I recorded the corrected numbers under Results in work.md.

I did not re-run the reflection probe, build, tests or audit. The implementer recorded a passing build, a passing audit and three focused test files (9 tests). No full test run is recorded, so the wider suite, including the MTP tests, rests on CI. The goal restatement matches the task, so there is no misread to record.

Remaining risk: .NET does not promise attribute order, so a future runtime change would show up only through that order test.
