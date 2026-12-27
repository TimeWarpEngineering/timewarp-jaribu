# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 28e24dc2370c4262f731bf8bbca389960baacadd..8c977012d11426cf31b761629aee053b64f5aa94
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-jaribu/test-runner.diagnostics.cs:112

Violation. Two runtime messages named the removed allowEmpty argument. Fixed in 7412677: the NoTests message and the no-registered-classes message (test-runner.summary.cs:131) both name TestRunOptions.AllowEmpty through nameof, and the NoTests message also names --allow-empty for dotnet test. The asserted prefixes are unchanged. mtp-node-identity.cs and test-runner.diagnostic-terminal.cs now assert the new text.

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-jaribu-testing-platform/jaribu-test-framework.cs:252

Opportunity, validation record gap for the MTP adapter. Fixed: work.md, under Round 1 fixes, records passing runs of mtp-tag-filter.cs (52.5s) and mtp-node-identity.cs (214.6s), plus the terminal runfile, with the command and the expected behavior.

### M3 — Severity: nit — Status: fixed

- Location: source/timewarp-jaribu/test-runner.class-run.cs:41

Opportunity, stale Design regions. Fixed in 7412677: the tag-environment sentence is deleted, test-runner.summary.cs says RunAllTests resolves tags once for all classes and the grand total, and every listed location uses the TestRunOptions property names. The coverage text in test-runner.cs no longer calls the options an argument.

### M4 — Severity: nit — Status: wontfix

- Location: tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs:12

Opportunity. Three Design comments that M3 did not list still use the old setting wording: test-runner.silent-no-ops.cs:12 (strictSignatures, allowEmpty), test-runner.reporting-cleanup.cs:16 (allowEmpty), and source/timewarp-jaribu/runfile-coverage-options.cs:8, which calls the coverage options an object passed to RunAllTests and an argument. Trigger (produced): a reader takes the setting name from the comment. Impact: wording only; the rules stated are still correct. Fix: use the TestRunOptions property names. Recurrence: none proposed. Wontfix rationale: no user sees this text and it does not justify another fix pass; correct it when those files next change.

## Reviewer notes

Reviewed the fix delta 28e24dc..8c97701 (four source files, two test files and the work.md record) and rechecked M1, M2 and M3 against the current code. The delta changes message text, Design comments and assertions; it does not change control flow. The --allow-empty option named in the new message exists in the MTP adapter. The test assertions got stricter, not weaker. A search for the removed setting names found no old-style callers, only sink parameters, private parameters, locals and three stale comments (M4, wontfix). The recorded build, focused runs and audit cover the delta. A read-only trial merge against the local master ref reported no conflicts, and a search of the C# lines master added found no calls using the old named arguments. The goal restatement still matches the task. Conclusion: no open findings; disposition accepted-exceptions.
