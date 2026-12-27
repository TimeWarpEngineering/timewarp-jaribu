# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 28e24dc2370c4262f731bf8bbca389960baacadd..8c977012d11426cf31b761629aee053b64f5aa94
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
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-jaribu/test-runner.diagnostics.cs:112

Violation. Two runtime messages named the removed allowEmpty argument. Fixed in 7412677: the NoTests message and the no-registered-classes message (test-runner.summary.cs:131) both name TestRunOptions.AllowEmpty through nameof, and the NoTests message also names --allow-empty for dotnet test. The asserted prefixes are unchanged. mtp-node-identity.cs and test-runner.diagnostic-terminal.cs now assert the new text.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-jaribu-testing-platform/jaribu-test-framework.cs:252

Opportunity, validation record gap for the MTP adapter. Fixed: work.md, under Round 1 fixes, records passing runs of mtp-tag-filter.cs (52.5s) and mtp-node-identity.cs (214.6s), plus the terminal runfile, with the command and the expected behavior.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-jaribu/test-runner.class-run.cs:41

Opportunity, stale Design regions. Fixed in 7412677: the tag-environment sentence is deleted, test-runner.summary.cs says RunAllTests resolves tags once for all classes and the grand total, and every listed location uses the TestRunOptions property names. The coverage text in test-runner.cs no longer calls the options an argument.

### M4 — Severity: nit — Status: wontfix

- Axis: general
- Location: tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs:12

Opportunity. Three Design comments that M3 did not list still use the old setting wording: test-runner.silent-no-ops.cs:12 (strictSignatures, allowEmpty), test-runner.reporting-cleanup.cs:16 (allowEmpty), and source/timewarp-jaribu/runfile-coverage-options.cs:8, which calls the coverage options an object passed to RunAllTests and an argument. Trigger (produced): a reader takes the setting name from the comment. Impact: wording only; the rules stated are still correct. Fix: use the TestRunOptions property names. Recurrence: none proposed. Wontfix rationale: no user sees this text and it does not justify another fix pass; correct it when those files next change.

## Reviewer summary

Round 2 review of task 109 at 8c97701, covering the changes since round 1 (28e24dc). No finding is open.

All three round 1 findings are fixed in 7412677:
- M1 (bug): both empty-run messages now name `TestRunOptions.AllowEmpty`, built with `nameof`. The empty-class message also mentions `--allow-empty` for `dotnet test`. Two tests now assert the new text.
- M2 (suggestion): `work.md` now records passing runs of `mtp-tag-filter.cs` and `mtp-node-identity.cs`, so the `dotnet test` adapter has a behavioral check on record.
- M3 (nit): the Design regions it listed now use the `TestRunOptions` property names. The stale tag-environment sentence is gone, and the summary region says tags are resolved once.

I found one new nit, M4, and marked it wontfix: three Design comments outside the fix still use the old setting wording. Their rules are still correct and no user sees them.

The disposition is accepted-exceptions. I updated the review section in `work.md` and wrote `review/disposition.md`; both are left unstaged for the host.

I ran no build, tests or audit, and relied on the recorded results. The branch is 12 commits behind master. A read-only trial merge against the local master ref reported no conflicts, and a search of the C# lines master added found no calls using the old named arguments. Ganda and Nuru still need to migrate when they update the package, as the card says.
