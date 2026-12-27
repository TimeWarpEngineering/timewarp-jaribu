## Goal (implementer restatement)

Repair `dev slow-tests --signoz`, and record the repository on each span
- **RR-run-artifacts-01:** `dev slow-tests --signoz` cannot read a real SigNoz response.
- **RR-run-artifacts-06:** Test spans do not say which repository they came from.
1. Save a live SigNoz response and make it the test fixture. This confirms the finding, which rests on SigNoz's public source and not on a query.
2. Read columns by `columnType` and `aggregationIndex` instead of by name (`slow-tests-signoz.cs:390-399`, `:443-450`). Throw when an expected column is missing.
3. Add the repository name to the exported resource (`jaribu-telemetry.export.cs:117-121`), and filter on it. Without this, the repaired report mixes every repository's tests.

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

- Round 1 M1. Treat a present null data property as zero rows after validating columns. Cover no failures and no tests with the live fixture.
- Round 1 M2. Document the repository resource, filter, older spans and column selection.

## Session

2026-12-27. Verified the original name-based parser, synthetic fixture, service-only query and exporter resource in the claimed tree.

Captured the live scalar response on 2026-12-27 from the configured SigNoz host using the original seven-day filters with a limit of five per query. Only JSON whitespace changed. Both queries returned aggregate names starting at `__result_0`. All three group columns also carried index zero, so column type matters. A second live query confirmed an empty window still has column metadata.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T00:58:12Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 35da6b9f-13c5-4893-806a-52c3bad9a623, max-turns 120, artifacts verdict.json — 2026-12-27T01:01:22Z

- Fix pass 2 addressed M1 and M2 using the saved response with null data and updated both user guides and Design regions.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T01:06:44Z

## Results

The slow-test report reads SigNoz aggregates by type and index, validates required columns and joins failures by test identity. Jaribu adds `jaribu.repository.name` to the exported resource and both queries filter on that name. Amuru resolves the Git origin name across worktrees and falls back to the checkout name without an origin. Older spans without the attribute are excluded. A null scalar result counts as zero rows after column validation.

### How to validate

- `./bin/dev build` passed after correcting analyzer findings.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/slow-tests.report.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.telemetry.cs` passed in one sequential invocation.
  - `slow-tests.report.cs` passed 3/3, including the live fixture, missing columns, ranking and failure rates.
  - `test-runner.telemetry.cs` passed 7/7, including the OTLP resource check and intentional failing child.
- Smoke with the SigNoz URL and API key configured after exporting tests. Run `./bin/dev slow-tests --signoz --since 30m --top 5`.
- Expect this repository's tests ranked by p50. The live run showed 5 of 20 groups, including both targeted suites and a timeout fixture with 100% failure rate.
- `ganda repo audit --fix` passed with 50 checks and no failures. The written-paths advisory lists three existing .editorconfig patterns for _Imports.cs, *.g.cs and **/bench-probe.g.cs.

- Fix pass 2 `./bin/dev build` passed after correcting the test variable name.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/slow-tests.report.cs` passed 4/4. Expect five ranked groups with zero failure rates when B is null, no groups when both are null, and an exception for a missing aggregate even with null rows.
- Fix pass 2 `ganda repo audit --fix` passed 50 checks with the same written-paths warning.

### Review

- Round 1, 2026-12-27, effort 2, roster `general`, reviewed c6f20076dc05c9bcbb302c78b91dbb4bc2a8a890. Open: 1 bug (M1), 1 suggestion (M2). Fixed: 0. Wontfix: 0. Disposition: pending a fix pass. Findings are in `review/round-1/`.
- Round 2, 2026-12-27, effort 1, roster `general`, reviewed the fix delta c6f20076dc05c9bcbb302c78b91dbb4bc2a8a890..2bd3110b389ac83cbe4898928b2410d5a42071b5. Final counts: bug 0 open, 1 fixed (M1); suggestion 0 open, 1 fixed (M2); nit 0. Wontfix: 0. Disposition: clean. The framework is `review/review-framework.md` and the result is in `review/round-2/`.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
