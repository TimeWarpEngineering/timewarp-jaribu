## Session

- Implementation under ganda task work 106, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T04:03:58Z

## Goal (implementer restatement)

Delete tests that check nothing or repeat another test.

- RR-runner-tests-01. Delete the six tests at `test-runner.tag-filtering.cs:29-69`, which only print a line.
- Keep the three method-name tests in that file and correct its Purpose.
- Repair `FilterTag_Should_IncludeMatchingClasses`. Add a class with a different tag and assert that none of its tests ran.
- A test that a tag filter removes is left out of the results.
- RR-runner-tests-09. Merge any assertion that only one copy has into the other, then delete the first.
- An empty class fails unless `allowEmpty` is set. Keep the exit-code check.
- Open generic methods are not discovered.
- `[Input(null)]` passes one null argument.
- Task 108 deletes the `TestHelpers` pair.
- Merge the `FormatTestName` copies.
- In `output/terminal-sink.tabular-output.cs` assert only the full color code.
- Check that each place still looks as described before changing it. Change only what this card names. Stop before a release.

## Notes

- Checked the current tests against task 094's runner-tests findings. The tag-filter, filter-parity and edges tests still exercise the six print-only scenarios.
- The runner currently reports a tag miss as skipped. Counting body executions works both with that representation and when filtered results are omitted.
- The status-line pair belongs to task 108. Both empty-class exit-code checks remain in exit-and-helpers.

## Results

Removed six print-only tests and made the multi-class filter test verify that the matching and untagged classes run while the differently tagged class stays idle. Consolidated duplicate tests for empty classes, discovery, null inputs and name formatting, preserving the distinct assertions and exit-code checks. Terminal color tests now require the full ANSI sequences.

### How to validate

- Smoke with `./bin/dev build`, then run `./bin/dev test` with the eight paths below in one invocation.
- Expect the three method-name tests to pass, the Integration filter to run two untagged tests and one matching test with zero Unit executions, and the consolidated tests to retain the discovery warnings, null row identity, terminal formatting and empty-class behavior.
- `./bin/dev build` passed after correcting two TWA0023 lambda parameter names.
- `tests/timewarp-jaribu/single-file-tests/api/test-runner.multi-class-registration.cs` passed.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.case-display.cs` passed.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.edges.cs` passed.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.exit-and-helpers.cs` passed.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs` passed.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filtering.cs` passed.
- `tests/timewarp-jaribu/single-file-tests/output/terminal-sink.tabular-output.cs` passed.
- `tests/timewarp-jaribu/single-file-tests/output/test-runner.reporting-cleanup.cs` passed.
- `ganda repo audit --fix` passed with 50 checks passed and zero failures. The existing `written-paths` advisory covers three unmatched patterns in `.editorconfig` at lines 11, 14 and 19.
