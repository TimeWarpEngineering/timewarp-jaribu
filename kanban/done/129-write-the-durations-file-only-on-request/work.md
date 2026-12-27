## Session

Task 129, implementer walk, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T09:30:44Z
- Review oracle, round 1: general reviewer (claude, model claude-opus-5-6), effort 1, 2026-12-27
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session a4048907-b027-4bda-a096-18a0a921eb53, max-turns 80, artifacts verdict.json — 2026-12-27T09:32:18Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T09:35:01Z
- Review oracle, round 2: general reviewer (claude, model claude-opus-5-6), effort 1, 2026-12-27

## Goal (implementer restatement)

- Write the durations file only when `JARIBU_DURATIONS_PATH` is set.
- RR-run-artifacts-05: Delete `JARIBU_DURATIONS`, the default path, and `OptOut`.
- Leave out rows for tests the filter removed.
- RR-run-artifacts-09: Small duplicates and leftovers to delete.
- Use `SlowTestReport.Read` and delete the second durations reader.
- Make `OutcomeName` and `FormatArguments` internal and delete the pass-through methods.
- Remove the durations on/off parser and clean up temp files.
- RR-benchmarks-03: `startup` and `fixtures` benchmarks mostly measure file writes and span export.
- Delete the benchmark opt-out from task 095.
- Check that in-process and launched hosts clear `OTEL_EXPORTER_OTLP_ENDPOINT`.
- Check each place against snapshot b64f65aa9. Change only what this card names. Stop before a release.
- M1: Say what now produces the file and build the message once so the two branches cannot drift.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

The current writer test already uses SlowTestReport.Read and disposes each temporary workspace. FormatCaseArguments and OutcomeFor already contain their implementations. PlanClass drops filtered methods before recording. Both benchmark entry points already clear the OTLP endpoint. Removing the durations switch eliminates the duplicate on/off parser. The CI suite explicitly requests its output directory.

## Results

Jaribu now collects case timings for a durations file only when the outer run starts with a nonblank `JARIBU_DURATIONS_PATH`. This avoids row construction and file writes during ordinary runs and removes the benchmark opt-out. Explicit file and directory destinations still work. Regression tests distinguish filtered cases from skipped cases and verify that a run without a path leaves no file. When no local report exists, `dev slow-tests` explains how to record durations or select an existing file.

### How to validate

- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.durations.cs` passed all five tests.
- `tests/timewarp-jaribu/single-file-tests/core/fixtures/durations-probe.cs` has no standalone test guard. The five tests ran it as a child process.
- Smoke by running the durations test above in a clean workspace.
- Expect no default artifact, one file at the requested destination, no nested or filtered rows, and null durations for skipped cases.
- `ganda repo audit --fix` passed 50 checks with zero failures and one advisory about three unmatched paths (`written-paths`).

#### Round 1 fix (M1)

- `dotnet run --file tools/dev-cli/dev.cs -- self-install` and `./bin/dev build` passed.
- No test file references `SlowTestsCommand`. M1 named no test file and this fix changed none.
- Smoke with `./bin/dev slow-tests` when `artifacts/jaribu` is absent and again when empty. Both exited zero with identical output.
- Expect the hint to mention the full dev test suite, `JARIBU_DURATIONS_PATH`, and `--file`. All three appeared.
- `./bin/dev slow-tests --file artifacts/jaribu/missing.json` still identified the missing path and exited zero.
- `ganda repo audit --fix` passed 50 checks with zero failures and one written-paths warning for three unmatched paths.

### Review

- Two rounds, effort 1, roster `general`. Round 1 reviewed e29fbeba323b558573a6e873d45369afb2979c4e. Round 2 reviewed the fix delta at d04f4f73ce011dded5c16f08724e30a0f6b95097.
- Final counts: 0 open, 1 suggestion fixed (M1), 0 wontfix.
- M1: the `dev slow-tests` hint "Run tests, or pass --file." was stale, because a run without `JARIBU_DURATIONS_PATH` no longer writes a file. Commit 7a31272 fixed it with one shared message for both branches.
- Disposition: clean. The goal restatement matches the task, so no misread is recorded.
- Files: `review/review-framework.md`, `review/round-1/`, `review/round-2/`.
