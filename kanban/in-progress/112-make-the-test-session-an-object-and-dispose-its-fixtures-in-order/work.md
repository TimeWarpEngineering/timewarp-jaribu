## Goal (implementer restatement)

Make the test session an object, and dispose its fixtures in order
- **RR-runner-06:** Session handle instead of four lifecycle counters.
- **RR-runner-03:** Constructed: dependent session fixtures are disposed at the same time.
- **RR-testing-platform-07:** Adapter code that has no effect can be deleted.
- Follow **Session object** in `synthesis.md`, not the handle proposed in the boundary file. A session owns its fixture instances and its count of active runs. `SessionFixture.GetAsync` finds the current one through an `AsyncLocal`.
- The adapter must keep the session and enter it for each request. This replaces its stack of session numbers.
- Delete the clear method, `ClearEpoch`, one `EndTestSessionAsync` overload, and both 512-attempt loops in the tests.
- Wait for each fixture's dispose before starting the next. When the token fires, start the rest without waiting.
- **Done when** a test creates and disposes its own session, and a fixture that yields during dispose finishes before the next one starts.
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

Implementer pass for task 112 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T05:12:33Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 2bf2f2df-7762-4712-9eef-b67c7b7c8491, max-turns 200, artifacts verdict.json — 2026-12-27T05:15:13Z

## Review

- Round 1: Blocked — open M1, M2, M3, M4

## Notes

Verified the counters, epoch, two reset loops, parallel disposal and adapter stack against the current tree. Task 113 names the capability and path escaping separately. This pass replaces the stack and builds the shared case predicate once as requested here.

The public session API changes. Use the returned TestSession with await using or pass it to EndTestSessionAsync with a cancellation token. Standalone calls share fixtures only inside a common session. A direct creation still running at final release disposes its orphan, while creation inside a live run keeps the session alive.

## Results

Each test session now owns its fixture instances, creation failures and active run references. The adapter enters its stored session for each request. The last release waits for each fixture in reverse creation order, so a dependent fixture can finish asynchronous cleanup before its dependency shuts down. Cancellation starts the remaining disposals and observes outstanding tasks without waiting.

### How to validate

Smoke by running `./bin/dev build` (passed), then the following files in one sequential `./bin/dev test` invocation from the repository root. Expect 71 passing tests across five files, including nested session restoration, independent runs, ordered asynchronous disposal and cancellation before or during disposal.

- `tests/timewarp-jaribu/single-file-tests/core/test-runner.session-fixture.cs` passed 27/27.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.session-fixture.concurrency.cs` is included by the session runfile and passed there. No standalone guard. CI also runs it.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.session-fixture.failure.cs` is included by the session runfile and passed there. No standalone guard. CI also runs it.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.session-fixture.lifecycle.cs` is included by the session runfile and passed there. No standalone guard. CI also runs it.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.cancellation.cs` passed 15/15.
- `tests/timewarp-jaribu/single-file-tests/core/test-runner.timeout-policy.cs` passed 15/15.
- `tests/timewarp-jaribu/single-file-tests/output/test-runner.diagnostic-terminal.cs` passed 4/4.
- `tests/timewarp-jaribu/single-file-tests/mtp/mtp-review-cleanups.cs` passed 10/10.
- `ganda repo audit --fix` passed 50 checks with zero failures. The written-paths advisory lists three existing .editorconfig patterns for _Imports.cs and generated files.

### Review

- Round 1, effort 3, roster `general`: 1 bug, 2 suggestions and 1 nit, all open (M1 to M4). No disposition yet, a fix pass is needed. Details are in `review/round-1/`.
