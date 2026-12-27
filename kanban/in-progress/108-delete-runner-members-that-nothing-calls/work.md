## Session

- Implementation of task 108 in the claimed worktree, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T04:14:06Z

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

## Notes

The repository search confirmed the caller relationships in RR-runner-10. SessionFixture stores the instance and adds its type to CreationOrder under RegistryLock. End-of-session cleanup still clears cached failures on retained entries. Clear drops the registry after checking for live instances.

## Results

Removed the beta.15 RunAllTests overload, unused status helpers and their two tests, and redundant discovery and tag-filter APIs. TestRunner.DiscoverTestCases now resolves filters directly, and DiscoverTests shares the lifecycle hook check with diagnostics. Simplified session fixture cleanup while preserving reverse disposal order and failure resets between sessions.

### How to validate

Smoke with the following build and targeted test command. Expect matching case identities across discovery and execution, unchanged exit codes, and disposal failures reported on the supplied terminal.

- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.exit-and-helpers.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.filter-parity.cs tests/timewarp-jaribu/single-file-tests/output/test-runner.diagnostic-terminal.cs` passed sequentially.
  - `core/test-runner.exit-and-helpers.cs` passed all 4 tests.
  - `core/test-runner.filter-parity.cs` passed all 5 tests.
  - `output/test-runner.diagnostic-terminal.cs` passed all 4 tests.
- `ganda repo audit --fix` passed 50 checks with zero failures. The written-paths advisory covers three existing .editorconfig patterns for _Imports.cs, *.g.cs and **/bench-probe.g.cs.
