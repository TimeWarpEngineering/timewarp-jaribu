## Session

Task 141 implementation in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T07:30:34Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 24061baa-6358-4428-8781-41494696e231, max-turns 80, artifacts verdict.json — 2026-12-28T07:32:00Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T07:33:50Z

## Goal (implementer restatement)

Warn when a test written as void never runs
- A `public static void X_Should_Y()` method on a test class is reported as a near-miss. The message names the method and says to return `Task`.
- The same method with parameters, and one declared on a base class, are reported once.
- A `void` method without that name form, and the lifecycle hooks, are still not reported.
- The warning can be seen in the output of a runfile and of `dotnet test`. If it is only stored on `TestRunStats.SignatureWarnings`, print it.
- Strict signatures turn it into an Error node, as for the other near misses.
- Update the Design region of `test-runner.diagnostics.cs` ("Ordinary void stays silent") and the user documentation.
- Jaribu's own fixtures that are `void` on purpose (`NonAsyncVoidMethod_Should_BeSkipped`, `NonQualifyingMethod_Should_BeSkipped` twice) still pass with the new expectation.
- Change Jaribu only. The other repositories fix their own tests when they take the next version. Stop before a release.

## Results

Jaribu now warns when a public static void method has text on both sides of `_Should_`. The warning names the method and explains that tests must return Task. Parameterized methods and methods declared on base classes each warn once. Strict signatures report each as an Error node. Ordinary helpers and lifecycle hooks keep their existing behavior. The tw-jaribu skill explains how to write a synchronous test that Jaribu discovers.

### How to validate

Smoke the default and strict runs with the following gates. Expect the runfile terminal and dotnet test to show the warning, a valid companion test to pass, and strict mode to fail on the void methods.

- `./bin/dev build` passed after fixing a TWA0023 lambda parameter name.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/{core/test-runner.discovery.cs,core/test-runner.runner-guards.cs,core/test-runner.silent-no-ops.cs,output/test-runner.reporting-cleanup.cs,mtp/mtp-node-identity.cs}` passed all five files in one sequential run.
  - `core/test-runner.discovery.cs` passed 3 tests.
  - `core/test-runner.runner-guards.cs` passed 8 tests, including terminal output and strict Error nodes.
  - `core/test-runner.silent-no-ops.cs` passed 19 tests.
  - `output/test-runner.reporting-cleanup.cs` passed 4 tests.
  - `mtp/mtp-node-identity.cs` passed 9 tests, including dotnet test warning and strict output.
  - `tests/timewarp-jaribu-mtp-validation/silent-no-op-tests.cs` has no `#if !JARIBU_MULTI` guard. The MTP test above exercised it through the validation assembly. CI runs it as part of that project.
- `ganda repo audit --fix` passed 50 checks with zero failures. The written-paths advisory concerns the existing `_Imports.cs` and `*.g.cs` patterns in .editorconfig.

#### Round 1 fix for M1

- `./bin/dev build` passed. No test files changed or were named in M1.
- `ganda repo audit --fix` passed all 50 checks with the existing written-paths warning for two unmatched paths.
- Smoke check the Test Methods section in `skills/tw-jaribu/SKILL.md` against the README near-miss guidance. Expect the same warning and strict behavior for parameterized and inherited methods, and a synchronous example ending in `return Task.CompletedTask;`.

### Review

- Round 1, effort 1, roster `general`, reviewed commit 12e82999eecf06a9595859d88a8e8bffc57480e1.
- Counts: 0 bugs, 1 suggestion open (M1), 0 nits.
- M1: `skills/tw-jaribu/SKILL.md:79` does not tell test authors that a `void` method named `X_Should_Y` now warns.
- Disposition: Fixed M1 in the Test Methods section. It now explains the warning, strict failure and synchronous return type.
- Round 2, effort 1, roster `general`, reviewed commit fa598745e99c6b324c9e0790f8c852ad5eb92412: M1 fixed, no new findings.
- Final counts: 0 open, 1 fixed (suggestion M1), 0 wontfix. Disposition: clean.
- Files: `review/review-framework.md`, `review/round-1/`, `review/round-2/`.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
