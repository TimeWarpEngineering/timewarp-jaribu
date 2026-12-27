## Session

2026-12-27, task 099 in the claimed Jaribu worktree. Task 098's invocation helper is present.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T01:39:43Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session b4045137-ea90-4f50-ad76-6605d39015fa, max-turns 80, artifacts verdict.json — 2026-12-27T01:42:06Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T01:49:01Z

## Goal (implementer restatement)

- Let a test skip itself while it runs.
- RR-runner-09: Runtime skip. `TestSkipped` prints SKIPPED and the test passes.
- Add `TestRunner.Skip(reason)`, which ends the test as Skipped through the outcome from task 098.
- Delete `TestHelpers.TestSkipped`. It prints SKIPPED while the test passes.
- A test that skips itself counts as Skipped in the node, the totals, and the durations record.
- Throw a type the outcome mapping turns into Skipped.
- Move the seven amuru sites to it (review T6, after T5 is released).
- Keep runtime skips out of tautology scoring and handle cancellation during CleanUp (M1, M2).
- Document runtime skips and the outcome rules for hooks and fixtures (M3, M4).
- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
## Notes

Confirmed the print-only helper at test-helpers.cs lines 39–43 and its two Jaribu test callers. The review's recommendations.md assigns the seven Amuru callers to T6 in timewarp-amuru after T5 is released. This card is T5.

## Results

`TestRunner.Skip(reason)` ends a synchronous or asynchronous test body and reports the reason on a Skipped node. Totals and the durations file reflect the skip, and tautology checks omit it. Cancellation during CleanUp changes a skipped result to Cancelled. CleanUp still runs and a cleanup failure makes the run fail. Removed the print-only `TestHelpers.TestSkipped` API. The new public `TestSkippedException` carries the reason through reflection and task completion.

### Review

- Round 1, effort 1, roster general, commit 7a20c72. Four open findings: M1 bug, M2 suggestion, M3 suggestion, M4 nit. The fix pass addressed all four findings below. Files are under `review/`.
- M1. Skipped baselines return before tautology scoring, including the instrumentation check.
- M2. Cancellation during CleanUp makes a passing or self-skipped body Cancelled. The fixture returns its pending task directly so a late continuation cannot change the next case's counters.
- M3 and M4. The readme, architecture page and runner design explain runtime skips, hook failures and cleanup outcomes.
- The restatement matches the task. No misread.
- Round 2, effort 2, roster general, commit 77d7737 (fix delta 6e25794). M1, M2, M3 and M4 are fixed. One new nit, M5, is wontfix: `skills/tw-jaribu/SKILL.md` lists `[Skip]` but not `TestRunner.Skip`. The readme, architecture page and agent.md already document it, so one more line in the skill does not hold this task.
- Final counts: bug 1 fixed; suggestion 2 fixed; nit 1 fixed, 1 wontfix; 0 open.
- Disposition: accepted-exceptions (M5, decided by the round 2 reviewer). The rounds are under `review/round-1/` and `review/round-2/`.

### How to validate

Smoke with `./bin/dev build` (passed after correcting the exception declaration, comment placement and a nullable test assertion), then run the following command once (four files passed).

```sh
./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.skip-exceptions.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.durations.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.exit-and-helpers.cs tests/timewarp-jaribu/single-file-tests/output/test-runner.diagnostic-terminal.cs
```

Expect these results.

- `core/test-runner.skip-exceptions.cs` passed 7/7. The two runtime skips report both reasons, zero passes and zero failures. A separate cleanup failure reports Error.
- `core/test-runner.durations.cs` passed 5/5. The runtime skip has outcome `skipped` and a null duration.
- `core/fixtures/durations-probe.cs` has no `#if !JARIBU_MULTI` guard. The durations suite ran it as a child process, including the multi-class case.
- `core/test-runner.exit-and-helpers.cs` passed 5/5, including pass and failure status text.
- `output/test-runner.diagnostic-terminal.cs` passed 5/5, including output to the supplied terminal.
- `ganda repo audit --fix` passed 50 checks with zero failures. One written-paths advisory lists existing .editorconfig patterns at lines 11, 14 and 19 for _Imports.cs and generated files.

#### Round 1 fixes

Smoke with `./bin/dev build` (passed), then run both files in sequence.

```sh
./bin/dev test tests/timewarp-jaribu/single-file-tests/core/test-runner.skip-exceptions.cs tests/timewarp-jaribu/single-file-tests/core/test-runner.cancellation.cs
```

Expect the following outcomes.

- `core/test-runner.skip-exceptions.cs` passed 8/8. Synchronous and asynchronous skips retain their reasons without node or run findings in normal and strict prove modes.
- `core/test-runner.cancellation.cs` passed 14/14. Interrupted CleanUp after a pass or skip reports Cancelled with one failure and zero skips.
- `core/test-runner.cancellation.fixtures.cs` has no `#if !JARIBU_MULTI` guard. The cancellation runfile includes it directly.
- `ganda repo audit --fix` passed 50 checks with zero failures after fitting the example into the existing readme line limit. The existing written-paths advisory remains.
