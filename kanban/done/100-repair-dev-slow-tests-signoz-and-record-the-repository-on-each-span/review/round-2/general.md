# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c6f20076dc05c9bcbb302c78b91dbb4bc2a8a890..2bd3110b389ac83cbe4898928b2410d5a42071b5
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tools/dev-cli/endpoints/slow-tests-signoz.cs:139

Violation, fixed in ecfa13f. A SigNoz query with no rows returned data null and made the whole report fail. ParseResponse now accepts a data property of kind Array or Null, resolves every required column first, and then skips a null result as zero rows. Absent data, any other kind, and a missing column still throw. SignozFixture_Should_AcceptNullRowsOnlyWithValidColumns covers query B null (five groups, failure rate 0), both null (empty list), and a missing aggregate with null rows (throws). The recorded run passed 4/4.

### M2 — Severity: suggestion — Status: fixed

- Location: documentation/telemetry.md:45

Opportunity, documentation drift, fixed in ecfa13f. telemetry.md now documents the jaribu.repository.name resource attribute, its origin-then-directory fallback, the filter on both queries, and that older spans are excluded. The readme states the repository scope and the exclusion. The Design regions in jaribu-telemetry.export.cs and slow-tests-signoz.cs record the repository identity, the filter, and why columns are read by columnType and aggregationIndex. The fallback wording matches Amuru's GetRepositoryNameAsync source.

## Reviewer notes

Reviewed the fix delta c6f2007..2bd3110 (commit ecfa13f plus kitchen commits) against M1, M2, the task and the implementer restatement, which still matches the task. The parser change is minimal and ordered correctly: columns are validated before a null result is skipped, so the missing-column rule is not weakened. An empty group list formats as a header with 0 of 0 groups. The new test uses the live fixture and asserts all three cases; moving the fixture read into a helper left the earlier assertions intact. The documentation and Design text agree with the exporter, the query builder and Amuru's repository name helper (read from its master source, not the pinned package). The recorded fix-pass build, targeted test and audit results cover the delta. No new findings. Not verified: a live SigNoz response with null data.
