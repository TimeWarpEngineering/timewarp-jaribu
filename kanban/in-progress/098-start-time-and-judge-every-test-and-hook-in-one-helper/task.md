# Start, time, and judge every test and hook in one helper

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 097

## Checklist

- [ ] **RR-runner-01:** `[Timeout]` does not count synchronous work before the first await.
- [ ] **RR-runner-04:** Constructed: a test that returns no task is Passed.
- [ ] **RR-runner-08:** One mapping from failure to node state instead of four.

## What to do

- The helper takes a timestamp before `Invoke` and gives the wait only the time that is left. Use it for the test body,
  the hooks, and fixture creation (`CreateAsync`).
- A body that finishes after its limit is Timeout. A method that returns no task is Error.
- The helper returns a closed outcome: Completed, Failed, FixtureFailed, TimedOut, or Cancelled. Map it to a result state
  once. Delete `FailureMark` and the lookup of a hook by its name.
- The runner still cannot interrupt a blocked thread. Keep that sentence in the Design region.
- **Done when** tests cover a synchronous body that exceeds its `[Timeout]`, and a body that returns null.

## Findings

### RR-runner-01

- **Where:** `test-runner.single-test.cs:254`, `:280-283`; `test-runner.cancellation.cs:97-99`,
  `:115-118`. The same order applies to hooks (`test-runner.hooks.cs:71-80`, `:327-345`) and to
  fixture creation (`session-fixture.cs:337`, `:362-366`).
- **Fix:** take a `TimeProvider` timestamp before `Invoke`. Pass the remaining budget to the wait,
  and report Timeout when the body finished after the budget was spent. Do this in one helper that
  owns both invoke and wait, used by the body, the hooks, and `CreateAsync`. The runner still
  cannot interrupt a blocked thread, and the Design region should keep saying so.

### RR-runner-04

- **Where:** `test-runner.single-test.cs:254`, `:309-313`; `test-runner.hooks.cs:336-340`
- **Fix:** delete both null branches and use one invoke helper that throws "did not return Task".
  `InvokeFault` then reports Error. This is the same helper that RR-runner-01 needs.

### RR-runner-08

- **Where:** `test-runner.single-test.cs:376-413`; `test-runner.timeout.cs:104-139`;
  `test-runner.hooks.cs:137-166`; `test-runner.class-run.cs:348-351`
- **Fix:** have the invoke helper from RR-runner-01 return a closed outcome (Completed, Failed,
  FixtureFailed, TimedOut, Cancelled), and map it to a state once. Delete `FailureMark` and the
  `lookupMethod` flag, and pass the `MethodInfo` that is already resolved.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b64f65aa9.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T4 of the repository review in task 094. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
