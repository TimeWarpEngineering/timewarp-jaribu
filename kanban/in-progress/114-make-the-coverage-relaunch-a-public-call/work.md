## Goal (implementer restatement)

- Make the coverage relaunch a public call.
- RR-run-artifacts-07: Consumers copy the check for the coverage relaunch.
- Runners call it first. It returns the child's exit code, or null when the caller should carry on.
- RR-run-artifacts-04: Constructed: a runner started with `-c Release` is measured as Debug.
- Pass the current build configuration to the child, or state the limit in the readme.
- Remove the property from `ci-test-suite.cs` if the runner does not need it.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Implementer in the claimed task 114 worktree. At the start of implementation the relaunch guard was internal and the file-based commands omit configuration. The transitive directives property is already absent from ci-test-suite.cs.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T06:15:06Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 8beb1b3b-b5c5-41c7-9f24-78f7c7d892b4, max-turns 80, artifacts verdict.json — 2026-12-27T06:17:58Z
- Fix pass 2 addresses round 1 findings M1, M2 and M3 within the original goal.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T06:25:50Z

## Results

Custom runners can call `RunfileCoverage.TryRelaunchAsync()` before setup and return the child exit code immediately. A null result lets the runner continue when coverage is off or the process is already instrumented. The README shows the call and explains the configuration limit. Jaribu relaunches a file-based runner from its `.cs` source with the SDK default configuration (normally Debug), even if you start its Release DLL or apphost. To measure Release, start a `.csproj` runner from its Release DLL or apphost. The two Nuru callers belong to the separate consumer recommendation T23.

### Round 1 disposition

- M1 fixed. The README and Results distinguish a built file-based runner from a compiled project host because the former still supplies a source entry point.
- M2 fixed. The direct-call test uses `[KnownTautology("child-process test")]` because the probe runs outside the prove process. All assertions remain in place.
- M3 fixed. The Purpose and Design comments on `RunfileCoverageOptions` name both callers.

### Review disposition

- Outcome: clean after 2 rounds, effort 1, reviewer axis `general`.
- Final counts: 0 open, 3 fixed (2 suggestions, 1 nit), 0 wontfix. Round 2 confirmed M1, M2 and M3 against commit 9b3f381 and raised nothing new.
- Review files: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md` (the host writes the round 2 files).

### How to validate

- Smoke — `./bin/dev build` passed on the fix pass.
- Expect — with coverage disabled the direct probe continues and returns 7 without invoking the tool. With coverage enabled the tool runs once and the parent returns the active child's 4.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs` passed all 17 tests.
- `tests/timewarp-jaribu/single-file-tests/core/fixtures/runfile-coverage-probe.cs` has no `#if !JARIBU_MULTI` guard. The suite executed this child fixture directly in both modes.
- `ganda repo audit --fix` passed on the fix pass. 50 checks passed, 0 failed. The existing written-paths warning lists three unmatched paths.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
