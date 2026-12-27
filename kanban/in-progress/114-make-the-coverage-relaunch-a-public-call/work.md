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

- Implementer in the claimed task 114 worktree. The relaunch guard remains internal and the file-based commands omit configuration. The transitive directives property is already absent from ci-test-suite.cs.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T06:15:06Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 8beb1b3b-b5c5-41c7-9f24-78f7c7d892b4, max-turns 80, artifacts verdict.json — 2026-12-27T06:17:58Z

## Results

Custom runners can call `RunfileCoverage.TryRelaunchAsync()` before setup and return the child exit code immediately. A null result lets the runner continue when coverage is off or the process is already instrumented. The README shows the call and documents the SDK default configuration for file-based relaunches. Use a compiled Release host to measure Release. The two Nuru callers belong to the separate consumer recommendation T23.

### How to validate

- Smoke — `./bin/dev build` passed after correcting two TWA0023 local names.
- Expect — with coverage disabled the direct probe continues and returns 7 without invoking the tool. With coverage enabled the tool runs once and the parent returns the active child's 4.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.runfile-coverage.cs` passed all 17 tests.
- `tests/timewarp-jaribu/single-file-tests/core/fixtures/runfile-coverage-probe.cs` has no `#if !JARIBU_MULTI` guard. The suite executed this child fixture directly in both modes.
- `ganda repo audit --fix` passed after condensing the README example to meet the line cap. 50 passed, 0 failed, one written-paths warning for three existing .editorconfig patterns.

## Review

- Round 1: Blocked — open M1, M2, M3
