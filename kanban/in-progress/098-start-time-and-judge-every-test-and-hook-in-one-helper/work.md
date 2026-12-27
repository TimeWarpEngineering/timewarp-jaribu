## Goal (implementer restatement)

Start, time, and judge every test and hook in one helper

- **RR-runner-01:** `[Timeout]` does not count synchronous work before the first await.
- **RR-runner-04:** Constructed: a test that returns no task is Passed.
- **RR-runner-08:** One mapping from failure to node state instead of four.

- The helper takes a timestamp before `Invoke` and gives the wait only the time that is left. Use it for the test body, the hooks, and fixture creation (`CreateAsync`).
- A body that finishes after its limit is Timeout. A method that returns no task is Error.
- The helper returns a closed outcome: Completed, Failed, FixtureFailed, TimedOut, or Cancelled. Map it to a result state once. Delete `FailureMark` and the lookup of a hook by its name.
- The runner still cannot interrupt a blocked thread. Keep that sentence in the Design region.
- **Done when** tests cover a synchronous body that exceeds its `[Timeout]`, and a body that returns null.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- 2026-12-27 · Implement task 098 after #91 (097).
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T01:07:51Z
- 2026-12-27 · Review round 1. Roster: general. Effort 3 (986 lines). Reviewer: Grok review oracle. No findings. Disposition: clean.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2b50a-b999-75f1-ad63-9b91e805119c, max-turns 200, artifacts verdict.json — 2026-12-27T01:19:56Z

## Review

- Round 1: Done

## Notes

- Verified the separate Invoke and wait paths, null-task success branches, exception marks and hook lookup against the claimed tree after 097.
- Fixture callers still receive the original exception. The enclosing invocation tracks fixture outcomes by exception identity so a caught failure cannot classify another test.
- Synchronous work can exhaust the budget. The runner still cannot interrupt a blocked thread.

## Results

Tests, lifecycle hooks and session fixture factories now share one invocation helper and one outcome-to-state mapping. The runner charges synchronous work against the timeout before starting the wait and reports a missing task as Error. Synthetic hook failures use the resolved method. Manual-clock tests cover an exhausted body budget, a partially spent setup budget and a null task.

### How to validate

- Smoke — Run the build and the named files below in one serial test command, then audit the tree.
- Expect — An 11 ms body with a 10 ms budget reports Timeout without arming a timer. A 4 ms setup leaves 6 ms of a 10 ms budget. A null task reports Error with “did not return Task”.
- `./bin/dev build` passed after correcting type-stem names, cancellation token order and collection syntax.
- `./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.{timeout-policy,cancellation,cleanup-outcome,setup-once,session-fixture,tautology,telemetry,edges}.cs` passed all eight files.
  - `test-runner.timeout-policy.cs` passed 15 tests.
  - `test-runner.cancellation.cs` passed 13 tests.
  - `test-runner.cleanup-outcome.cs` passed 4 tests.
  - `test-runner.setup-once.cs` passed 15 tests.
  - `test-runner.session-fixture.cs` passed 31 tests.
  - `test-runner.tautology.cs` passed 22 tests.
  - `test-runner.telemetry.cs` passed 7 tests.
  - `test-runner.edges.cs` passed 10 tests.
- `test-runner.timeout-policy.fixtures.cs` has no `#if !JARIBU_MULTI` guard. The timeout-policy runfile includes it, and CI covers the multi-file build.
- `ganda repo audit --fix` passed 50 checks with zero failures and one advisory for three unmatched written paths. It reduced the suppression baseline after the redundant cleanup catch was removed.

Review round 1 (general, effort 3) compared the branch with the task and with the goal restatement. No misread. No findings. Counts: bug 0, suggestion 0, nit 0. Disposition: clean. The host writes `review/round-1/` from the review answer. Framework: `review/review-framework.md`.
