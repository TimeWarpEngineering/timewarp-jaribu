## Goal (implementer restatement)

- Let the standalone runner read command-line options.
- RR-x-04: The standalone runner cannot read command-line options. timewarp-ganda parses them in 19 places.
- Add an entry point that takes the program's arguments and builds TestRunOptions.
- Use the option names of the MTP adapter, including --exclude-tag and repeated options.
- Done when JARIBU_FILTER_TAG=ci,smoke selects both tags through the new entry point.
- Then replace the 19 copies with that call (work in timewarp-ganda).
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

- M1. Fail RunAllTests when a class or method filter produces no test node. Keep the per-class result unchanged.
- M2. Document FromArgs and the empty selection rule in the shipped skill and architecture guide.

## Session

- 2026-12-27 implementer. Task 109 is present. RunAllTests takes TestRunOptions and has no argument parser. The 19 caller migrations belong to timewarp-ganda.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T05:30:40Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session a1451f49-31f1-4b2e-a7b9-ba264de00210, max-turns 120, artifacts verdict.json — 2026-12-27T05:33:52Z

- 2026-12-27 fix pass 2. Addressed M1 and M2 from round 1.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T05:41:03Z

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

- Compared the MTP option provider and framework with the runner after task 109. The adapter filters the full class name before running classes. ClassNameContains now allows standalone runs and discovery to do the same.
- Absent CLI tag lists stay null so TestFilter still handles environment defaults at depth zero. Each command-line value is a literal tag. Unknown options and invalid arity throw ArgumentException.

## Results

Standalone programs can now call `TestRunner.RunAllTests(TestRunOptions.FromArgs(args))` to use the Jaribu options exposed by the MTP adapter. Repeated and grouped tags work for both inclusion and exclusion. Each list overrides only its corresponding environment variable. The runner also accepts class and method filters, signature and empty-run policies, and the four coverage and tautology switches. If class or method filters produce no test nodes across the run, RunAllTests names the filters and exits 1 even with --allow-empty. Skipped nodes count as matches. The shipped skill and architecture guide explain this behavior.

### How to validate

- Smoke — run `JARIBU_FILTER_TAG=ci,smoke dotnet run --file tests/timewarp-jaribu/single-file-tests/core/fixtures/tag-filter-probe.cs`.
- Expect — Keep (ci), Smoke, SmokeSlow and Untagged pass. Slow is skipped. Adding `-- --exclude-tag slow` also skips SmokeSlow.
- Smoke — repeat the probe with `-- --filter-class MissingClass` and then `-- --filter-method MissingMethod --allow-empty`.
- Expect — both exit 1 and name the unmatched filter. With no environment filters, `-- --filter-class tagfilterprobe` passes all five tests.
- `./bin/dev build` passed on fix pass 2.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.tag-filter.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.silent-no-ops.cs tests/timewarp-jaribu/single-file-tests/mtp/mtp-node-identity.cs` passed all three files in sequence.
  - `test-runner.tag-filter.cs` passed 13 tests including both filter misses and a matching class.
  - `test-runner.silent-no-ops.cs` passed 16 tests including per-class filter behavior.
  - `mtp-node-identity.cs` passed 9 tests including class filtering.
- `tests/timewarp-jaribu/single-file-tests/core/fixtures/tag-filter-probe.cs` has no JARIBU_MULTI guard. The parent test executed it as a child process and verified both environment tags and CLI overrides.
- `ganda repo audit --fix` passed 50 checks with 0 failures and one written-paths warning for three unmatched paths.

### Review disposition

- Rounds: 2. Roster: `general` (effort 2 in round 1, effort 1 in round 2).
- Final counts: bug 1 fixed; suggestion 1 fixed; nit 1 wontfix; 0 open.
- Disposition: accepted-exceptions. M3 (nit): `readme.md` and one line of the shipped skill do not state the name-filter exit rule. The skill's standalone section and `documentation/architecture.md` state it, and the run prints the unmatched filter, so it does not hold the walk.
- Files: `review/review-framework.md`, `review/round-2/merged.md` (written by the host), `review/disposition.md`.

## Review

- Round 1, effort 2, roster `general`, commit 064472e: M1 (bug) and M2 (suggestion) are open. Fix pass 2 addressed both findings with a run-wide check, child probes and standalone documentation.
