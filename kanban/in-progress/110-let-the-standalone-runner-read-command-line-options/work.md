## Goal (implementer restatement)

- Let the standalone runner read command-line options.
- RR-x-04: The standalone runner cannot read command-line options. timewarp-ganda parses them in 19 places.
- Add an entry point that takes the program's arguments and builds TestRunOptions.
- Use the option names of the MTP adapter, including --exclude-tag and repeated options.
- Done when JARIBU_FILTER_TAG=ci,smoke selects both tags through the new entry point.
- Then replace the 19 copies with that call (work in timewarp-ganda).
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Session

- 2026-12-27 implementer. Task 109 is present. RunAllTests takes TestRunOptions and has no argument parser. The 19 caller migrations belong to timewarp-ganda.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T05:30:40Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session a1451f49-31f1-4b2e-a7b9-ba264de00210, max-turns 120, artifacts verdict.json — 2026-12-27T05:33:52Z

## Review

- Round 1: Blocked — open M1, M2

## Notes

- Compared the MTP option provider and framework with the runner after task 109. The adapter filters the full class name before running classes. ClassNameContains now allows standalone runs and discovery to do the same.
- Absent CLI tag lists stay null so TestFilter still handles environment defaults at depth zero. Each command-line value is a literal tag. Unknown options and invalid arity throw ArgumentException.

## Results

Standalone programs can now call `TestRunner.RunAllTests(TestRunOptions.FromArgs(args))` to use the Jaribu options exposed by the MTP adapter. Repeated and grouped tags work for both inclusion and exclusion. Each list overrides only its corresponding environment variable. The runner also accepts class and method filters, signature and empty-run policies, and the four coverage and tautology switches.

### How to validate

- Smoke — run `JARIBU_FILTER_TAG=ci,smoke dotnet run --file tests/timewarp-jaribu/single-file-tests/core/fixtures/tag-filter-probe.cs`.
- Expect — Keep (ci), Smoke, SmokeSlow and Untagged pass. Slow is skipped. Adding `-- --exclude-tag slow` also skips SmokeSlow.
- `./bin/dev build` passed after correcting comment placement and test variable names.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filter.cs` passed all 11 tests.
- `tests/timewarp-jaribu/single-file-tests/core/fixtures/tag-filter-probe.cs` has no JARIBU_MULTI guard. The parent test executed it as a child process and verified both environment tags and CLI overrides.
- `ganda repo audit --fix` passed after condensing the README example to fit the line cap. 49 checks passed, 0 failed, 2 warnings. The report notes unmatched .editorconfig paths and the separate live task 112.

### Review

- Round 1, effort 2, roster `general`, commit 064472e: M1 (bug) and M2 (suggestion) are open. No disposition yet; a fix pass is needed.
