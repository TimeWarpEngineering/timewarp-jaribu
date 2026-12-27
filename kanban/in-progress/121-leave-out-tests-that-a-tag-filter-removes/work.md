## Session

- Implementation by Codex in the task 121 claim, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T08:05:46Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session f670f40f-0d48-47a3-871b-3b7f2b230e38, max-turns 120, artifacts verdict.json — 2026-12-27T08:08:04Z

## Goal (implementer restatement)

- Leave out tests that a tag filter removes, in discovery and in the run.
- RR-x-01 — Tests removed by a tag filter are reported as skipped. Leave them out.
- Keep Skipped for `[Skip]`, and keep a rejected attribute as an Error.
- Print one line with the number removed. The class branch and the tag messages go away.
- Change `test-runner.filter-parity.cs` to expect the same set on both sides.
- RR-testing-platform-04 — A tag that matches nothing fails under `dotnet test`.
- RR-run-artifacts-02 — Stop sending a span for each test the filter removed, and put a skipped count on the class span.
- Raise the queue limit as well, for suites with many fast tests.
- Check that each place still looks as described since snapshot b64f65aa9. Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5

## Notes

- The class and method paths still produced Skipped nodes. Both now apply the same tag checks before expanding input rows. Counts refer to methods after name and method predicates, before row and case selection.
- Commit `d50acd1` already raised the OTLP queue from 2,048 to 32,768 with an environment override and added a 4,096-test export probe. Retained that limit. Class spans distinguish filtered methods from skipped cases.
- The decision selects the “If yes” path. MTP receives zero nodes for an empty tag selection and applies its own zero-test policy.

## Results

Discovery and execution now omit methods removed by tag filters. Runs report one removal count and class spans record filtered and skipped counts separately. Selected `[Skip]` methods still report Skipped and rejected attributes still report Error. Empty tag selections now reach the default `dotnet test` zero-test policy and exit with code 8.

### How to validate

- Smoke by running the files below in a single `./bin/dev test` invocation. The MTP cases launch the validation project with include, exclude and combined filters.
- Expect identical discovered and reported IDs, no hooks or test spans for filtered methods, and all 4,096 spans in the fast export probe. An unmatched tag on the EdgeCase class should return 8.
- `./bin/dev build` passed after correcting a TWA0023 parameter name.
- `./bin/dev test` with the following files passed all 11 sequentially.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.edges.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.filter-parity.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.input-identity.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.setup-once.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filter.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/core/test-runner.telemetry.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/mtp/mtp-tag-filter.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/mtp/mtp-validation-harness.cs` passed.
  - `tests/timewarp-jaribu/single-file-tests/output/test-runner.reporting-cleanup.cs` passed.
- `ganda repo audit --fix` passed 50 checks with zero failures. One advisory flagged existing unmatched `.editorconfig` patterns for `_Imports.cs`, `*.g.cs` and `**/bench-probe.g.cs`.

### Review

- Round 1 reviewed commit `a0ff6dc` on the `general` axis at effort 2. The goal restatement matches the task, so no misread was recorded.
- Open after round 1: 2 bugs (M1, M2), 2 suggestions (M3, M4) and 1 nit (M5). There is no disposition yet. A fix pass is needed.
- The findings are in `review/round-1/`.
