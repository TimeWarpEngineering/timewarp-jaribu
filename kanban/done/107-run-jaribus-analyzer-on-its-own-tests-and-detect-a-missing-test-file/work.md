## Goal (implementer restatement)

Run Jaribu's analyzer on its own tests, and detect a missing test file
- **RR-runner-tests-02:** The suite does not run Jaribu's own analyzer.
- **RR-runner-tests-06:** A test file missing from the CI list is not noticed.
- Add the analyzer project to `tests/Directory.Build.props` as an analyzer reference. Suppress its rules on fixture classes that are empty on purpose. The number of reports is unknown until the first build.
- Replace the six names in `test-runner.runner-guards.cs:261-272` with a test that compares the files under `single-file-tests/` with the CI lists. Compare with both lists, so that it still works after task 131.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

- Read files that call `RegisterTests<` and compare them with the list.

## Session

- Task 107, implement oracle in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T04:24:13Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session bd7e0a5e-7b26-4166-ac4c-d1b9da067ad8, max-turns 80, artifacts verdict.json — 2026-12-27T04:26:02Z

## Review

- Round 1: Done

## Notes

- Confirmed the six class assertions and the shared props import. The MTP project adds sibling partials. Task 131 will move some suites to the CI runner alone, so the guard checks the union of explicit Compile paths. Child probes under fixtures register separately.
- The first build reported 143 JARIBU1002 fixture errors. Used the card's fallback. All 33 suites declare their own module initializer. The opt-in filter checks that convention across partial classes. A suite registered only from a separate class would need to adopt that convention to receive diagnostics. The dedicated analyzer fixture opts out to keep testing all four rules.

## Results

Jaribu now runs its tautology analyzer on its own self-registering test classes. The runner guard checks registered source files against the shared and runner-specific compile lists and reports missing paths. Intentional fixture methods stay outside this check, and the analyzer's default behavior for consumers is unchanged.

### How to validate

- Smoke with `./bin/dev build`. Passed after scoping fixture analysis and correcting style diagnostics.
- Ran both files in one `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.tautology.cs` invocation.
- `test-runner.runner-guards.cs` passed all 7 tests.
- `test-runner.tautology.cs` passed all 22 tests, including the four analyzer diagnostics.
- Expect an assertion-free method on a self-registering suite to fail compilation with JARIBU1002 and an unlisted registration file to fail the guard with its relative path. Verified both independently with temporary probes via `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.runner-guards.cs`, then removed the probes.
- `ganda repo audit --fix` passed 50 checks with 0 failures and one non-blocking written-paths warning for three unmatched paths.

### Review disposition

- Round 1, effort 1, roster `general`, reviewed commit `f1a8d8a1e37f8aa3878453042ef030db379d3eca`.
- Findings: 0 bug, 0 suggestion, 0 nit. Disposition: `clean`.
- The restatement matches the task. No misread recorded.
- The reviewer read the diff and the recorded results. It did not rerun the build, tests, or audit.
- Review files: `review/review-framework.md` and `review/round-1/`.
