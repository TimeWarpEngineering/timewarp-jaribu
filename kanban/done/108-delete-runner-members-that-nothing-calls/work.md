## Session

- Implementation of task 108 in the claimed worktree, 2026-12-27.
- Fix pass 2 covers round 1 findings M1, M2 and M3 in the runner documentation.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T04:14:06Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 69bf3bb6-f32a-4b7f-b6ea-9ee3df474f7f, max-turns 80, artifacts verdict.json — 2026-12-27T04:15:48Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T04:17:21Z

## Goal (implementer restatement)

Delete runner members that nothing calls (RR-runner-10).

- Delete the old five-argument `RunAllTests`, the beta.15 signature.
- Delete `TestHelpers.TestPassed` and `TestHelpers.TestFailed`, with the tests that only cover them.
- Delete public `TestCaseIdentity.DiscoverTestCases`, keeping its public twin `TestRunner.DiscoverTestCases`.
- Delete `TestCaseIdentity.EnumerateReportedCases(…, string?)`.
- Delete `TestFilter.IncludeOnly`.
- Delete `TagSelection.NoneTagSelection`.
- Delete `TestFilter.TagMissMessage(string)`.
- Delete the second loop's dispose branch.
- Delete clearing each exception just before `Registry.Clear()`.
- Call `IsHookName` in `DiscoverTests` instead of repeating its list.
- The tests that name `EnumerateReportedCases` in `[Proves]` should name `DiscoverTestCases` instead.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
## Notes

The repository search confirmed the caller relationships in RR-runner-10. SessionFixture stores the instance and adds its type to CreationOrder under RegistryLock. End-of-session cleanup still clears cached failures on retained entries. Clear drops the registry after checking for live instances.

## Results

Removed the beta.15 RunAllTests overload, unused status helpers and their two tests, and redundant discovery and tag-filter APIs. TestRunner.DiscoverTestCases now resolves filters directly, and DiscoverTests shares the lifecycle hook check with diagnostics. Simplified session fixture cleanup while preserving reverse disposal order and failure resets between sessions. Updated the runner design notes, README, Jaribu skill and agent guide to remove references to the deleted APIs.

### Review

- Round 1, effort 1, roster `general`, commit b06daf63a: 3 open suggestions, 0 bugs, 0 nits. Fix pass 2 addressed all three suggestions.
- M1 (fixed): the Design region in `source/timewarp-jaribu/test-runner.cs` described the deleted beta.15 signature.
- M2 (fixed): `readme.md` and `skills/tw-jaribu/SKILL.md` documented that signature.
- M3 (fixed): `agent.md` listed `TestPassed/TestFailed`.
- Round 2, effort 1, roster `general`, commit a3960b3b3: M1, M2 and M3 confirmed fixed, no new findings.
- Disposition: clean. Final counts: 0 open, 3 fixed suggestions, 0 wontfix.
- Files: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.

### How to validate

Smoke with the following build and targeted test command. Expect matching case identities across discovery and execution, unchanged exit codes, and disposal failures reported on the supplied terminal.

- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.exit-and-helpers.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.filter-parity.cs tests/timewarp-jaribu/single-file-tests/output/test-runner.diagnostic-terminal.cs` passed sequentially.
  - `core/test-runner.exit-and-helpers.cs` passed all 4 tests.
  - `core/test-runner.filter-parity.cs` passed all 5 tests.
  - `output/test-runner.diagnostic-terminal.cs` passed all 4 tests.
- `ganda repo audit --fix` passed 50 checks with zero failures. The written-paths advisory covers three existing .editorconfig patterns for _Imports.cs, *.g.cs and **/bench-probe.g.cs.


#### Fix pass 2

Smoke check the runner design notes, README, Jaribu skill and agent guide for `beta.15`, `TestPassed` and `TestFailed`. Expect no matches. The search passed, and the Cobertura path and host relaunch instructions remain intact. Only comments and documentation changed. No test files changed or were named for rerun, so the build and tests above still apply.

- `ganda repo audit --fix` passed 49 checks with zero failures and two advisories about the concurrent task 106 walk and three unmatched paths.
