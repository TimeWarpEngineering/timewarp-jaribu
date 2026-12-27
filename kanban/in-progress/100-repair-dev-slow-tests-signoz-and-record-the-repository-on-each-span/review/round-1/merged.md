# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 76f886a463b43397f9e91a7491616e937baf1942..c6f20076dc05c9bcbb302c78b91dbb4bc2a8a890
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tools/dev-cli/endpoints/slow-tests-signoz.cs:141

Violation. A SigNoz query with no rows makes the whole report fail. Trigger (produced): any window where query B finds no failed, timed_out, error or cancelled test, or where query A finds no tests, such as a short --since or a repository whose tests all pass. SigNoz's readAsScalar (pkg/querier/consume.go) declares `var data [][]any` and only appends per row, and ScalarData.Data is tagged `json:"data"` without omitempty, so zero rows serialize as "data": null beside full column metadata. I found no step in postprocess.go that turns the null into an empty array for this request. ParseResponse requires data.ValueKind == Array and now throws "SigNoz query B is missing columns or data.", so the command prints that and exits 2. The code before this change skipped such a result, so this is a regression. Impact: the report is lost exactly when nothing failed, even though query A has rows. Fix: treat a present data property of kind Null as zero rows after the columns are validated; keep throwing when data is absent or is another kind, and keep the missing-column throws. Recurrence: extend slow-tests.report.cs with the live fixture where result B has data null (groups still rank, failure rate 0) and where both are null (empty list). Check: read from SigNoz's public source on main; a live query to confirm it was denied by the permission mode. The Session note says an empty window still has column metadata but does not say what data held.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/telemetry.md:57

Opportunity, documentation drift. The new behavior is not written down where readers look. Trigger (produced): someone runs `dev slow-tests --signoz` after this change and gets few or no rows, because spans exported by an older Jaribu package have no jaribu.repository.name and are filtered out. telemetry.md:57 and readme.md:666 still say the query ranks spans for service TimeWarp.Jaribu only, and telemetry.md lists span attributes without the new resource attribute. The Design regions in jaribu-telemetry.export.cs:7 and slow-tests-signoz.cs:5 also omit the repository name, its origin-then-directory fallback, the filter, and why columns are read by type and index. Impact: an empty report looks like a fault, and the reason for the column rule is lost. Fix: add the resource attribute and the repository filter, including that older spans are excluded, to telemetry.md; correct the readme sentence; add one or two lines to each Design region. Recurrence: judgment only; no check is proposed.

## Reviewer summary

Round 1 review of task 100 at c6f2007. The change does what the card asks: columns are read by columnType and aggregationIndex, missing columns throw, the fixture is a saved SigNoz response, and the exported resource carries jaribu.repository.name, which both queries filter on. The implementer's restatement matches the task, so there is no misread to record.

Two findings are open. M1 (bug): SigNoz's public source returns "data": null for a scalar query with no rows, and the new parser throws on that. `dev slow-tests --signoz` would therefore fail whenever the window has no failed tests, or no tests at all. The old code skipped such a result. M2 (suggestion): the telemetry doc, the readme and the Design regions do not mention the repository attribute or filter.

I ran no build, test, audit or hooks; I relied on the recorded results, which cover the change except for the empty-result case in M1. I tried one live SigNoz query to check M1, but the permission mode denied it, so M1 rests on SigNoz's source on its main branch and not on a live response.

One point for a human, not raised as a finding: this repository is public and the fixture holds test names from other repositories. Architecture, Ramani and Jaribu are public. I could not find the owner of EvidenceShotsPlaywright_ or Capture072 in any local master checkout, so I cannot say whether those two names come from a private repository.

## Reviewer detail

fix pass needed for open findings M1, M2
