# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c6f20076dc05c9bcbb302c78b91dbb4bc2a8a890..2bd3110b389ac83cbe4898928b2410d5a42071b5
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/slow-tests-signoz.cs:139

Violation, fixed in ecfa13f. A SigNoz query with no rows returned data null and made the whole report fail. ParseResponse now accepts a data property of kind Array or Null, resolves every required column first, and then skips a null result as zero rows. Absent data, any other kind, and a missing column still throw. SignozFixture_Should_AcceptNullRowsOnlyWithValidColumns covers query B null (five groups, failure rate 0), both null (empty list), and a missing aggregate with null rows (throws). The recorded run passed 4/4.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/telemetry.md:45

Opportunity, documentation drift, fixed in ecfa13f. telemetry.md now documents the jaribu.repository.name resource attribute, its origin-then-directory fallback, the filter on both queries, and that older spans are excluded. The readme states the repository scope and the exclusion. The Design regions in jaribu-telemetry.export.cs and slow-tests-signoz.cs record the repository identity, the filter, and why columns are read by columnType and aggregationIndex. The fallback wording matches Amuru's GetRepositoryNameAsync source.

## Reviewer summary

Round 2 review of task 100 at 2bd3110, covering the delta since c6f2007. Both round 1 findings are fixed and I found no new ones, so the disposition is clean.

M1: `dev slow-tests --signoz` now treats a null `data` field as zero rows, after it has checked the columns. A window with no failed tests keeps its ranking, and an empty window prints an empty report. Missing `data`, other kinds of `data` and missing columns still throw. A new test on the saved SigNoz response covers all-null failures, all-null results, and a missing aggregate with null rows.

M2: telemetry.md, the readme and both Design regions now describe the repository attribute, the filter, the exclusion of older spans, and why columns are read by type and index. I checked the origin-then-directory fallback wording against Amuru's source and it matches.

I ran no build, tests, audit or hooks. I relied on the implementer's record: build passed, slow-tests.report.cs passed 4/4, audit passed 50 checks. The telemetry suite was not rerun in the fix pass; the only change to that exporter file since its recorded 7/7 pass is two comment lines.

Remaining limits: the null shape for zero rows comes from SigNoz's public source as read in round 1, and neither round's record shows a live response with it. The round 1 note for a human still stands: this public repository's fixture holds test names from other repositories, and the owner of EvidenceShotsPlaywright_ and Capture072 was not identified.

I added the round 2 disposition to work.md and left it unstaged for the host.
