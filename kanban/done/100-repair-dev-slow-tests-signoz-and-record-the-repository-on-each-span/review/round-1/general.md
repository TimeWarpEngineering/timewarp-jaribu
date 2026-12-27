# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 76f886a463b43397f9e91a7491616e937baf1942..c6f20076dc05c9bcbb302c78b91dbb4bc2a8a890
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tools/dev-cli/endpoints/slow-tests-signoz.cs:141

Violation. A SigNoz query with no rows makes the whole report fail. Trigger (produced): any window where query B finds no failed, timed_out, error or cancelled test, or where query A finds no tests, such as a short --since or a repository whose tests all pass. SigNoz's readAsScalar (pkg/querier/consume.go) declares `var data [][]any` and only appends per row, and ScalarData.Data is tagged `json:"data"` without omitempty, so zero rows serialize as "data": null beside full column metadata. I found no step in postprocess.go that turns the null into an empty array for this request. ParseResponse requires data.ValueKind == Array and now throws "SigNoz query B is missing columns or data.", so the command prints that and exits 2. The code before this change skipped such a result, so this is a regression. Impact: the report is lost exactly when nothing failed, even though query A has rows. Fix: treat a present data property of kind Null as zero rows after the columns are validated; keep throwing when data is absent or is another kind, and keep the missing-column throws. Recurrence: extend slow-tests.report.cs with the live fixture where result B has data null (groups still rank, failure rate 0) and where both are null (empty list). Check: read from SigNoz's public source on main; a live query to confirm it was denied by the permission mode. The Session note says an empty window still has column metadata but does not say what data held.

### M2 — Severity: suggestion — Status: open

- Location: documentation/telemetry.md:57

Opportunity, documentation drift. The new behavior is not written down where readers look. Trigger (produced): someone runs `dev slow-tests --signoz` after this change and gets few or no rows, because spans exported by an older Jaribu package have no jaribu.repository.name and are filtered out. telemetry.md:57 and readme.md:666 still say the query ranks spans for service TimeWarp.Jaribu only, and telemetry.md lists span attributes without the new resource attribute. The Design regions in jaribu-telemetry.export.cs:7 and slow-tests-signoz.cs:5 also omit the repository name, its origin-then-directory fallback, the filter, and why columns are read by type and index. Impact: an empty report looks like a fault, and the reason for the column rule is lost. Fix: add the resource attribute and the repository filter, including that older spans are excluded, to telemetry.md; correct the readme sentence; add one or two lines to each Design region. Recurrence: judgment only; no check is proposed.

## Reviewer notes

Reviewed the full diff from 76f886a to c6f2007 against the task, the implementer restatement and the recorded results: the OTLP resource change, the SigNoz request and parser, the slow-tests command, the fixture and both test files. The restatement matches the task. Column lookup by columnType and aggregationIndex agrees with SigNoz's source and with the saved fixture, where group columns also carry index 0. Missing columns throw and are tested. The repository name comes from the same Amuru helper on the export and query sides, so the two values agree across worktrees; the filter value is escaped; and a git process that cannot start is reported without stopping the test run. The test edits replace the synthetic fixture with a live one and keep the earlier ranking and failure-rate assertions, so no check was weakened. The empty-result path is the one correctness defect (M1): the parser rejects the null data that SigNoz's source produces for zero rows, and no test covers it. Documentation and Design regions lag the change (M2). The recorded build, test, smoke and audit results cover the change apart from the M1 case. Not verified: a live empty response, because the SigNoz query tool was denied, and the owning repository of two test names in the public fixture (EvidenceShotsPlaywright_ and Capture072).
